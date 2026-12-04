using HarmonyLib;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing.Text;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Multiplayer.Utils;

namespace Multiplayer;

public static class CursedUI
{
    public static GameObject MultiplayerCanvas = new GameObject("Multiplayer Canvas", new System.Type[] { typeof(Canvas), typeof(RectTransform), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Image) });
    public static GameObject eventSystemObj = new GameObject("EventSystem", new System.Type[] { typeof(Transform), typeof(EventSystem), typeof(InputSystemUIInputModule) });

    #region GameObjects
    public static GameObject lobbyMenuObj = new GameObject("Lobbies Menu", new System.Type[] { typeof(RectTransform) });
    public static GameObject scrollViewObj = new GameObject("Scorll View", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image) });
    public static GameObject showLobbyButtonObj = new GameObject("Show Lobby Button", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button) });
    public static GameObject hideLobbyButtonObj = new GameObject("Hide Lobby Button", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button) });
    public static GameObject hostButtonObj = new GameObject("Host Button", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button) });
    public static GameObject lobbyIDObj = new GameObject("Lobby ID", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject lobbyIDBackgroundObj = new GameObject("Lobby ID Background", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image) });
    public static GameObject lobbyButtonObj = new GameObject("Lobby Button", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button) });
    public static GameObject lobbyNameInputFieldObj = new GameObject("Lobby Name Input Field", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField) });
    public static GameObject inputFieldTextObj = new GameObject("Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject inputFieldPlaceholderObj = new GameObject("Placeholder", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject joinLobbyButtonObj = new GameObject("Join Lobby Button", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button) });
    public static GameObject backButtonObj = new GameObject("Back Button", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button) });
    public static GameObject startGameButtonObj = new GameObject("Start Game Button", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button) });

    public static GameObject waitingTextObj = new GameObject("Waiting Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject menuButtonCoverObj = new GameObject("Menu Cover", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image) });
    public static GameObject bossEffectsToggleObj = new GameObject("Boss Effects Toggle", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button) });
    public static GameObject noBossEffectsTextObj = new GameObject("Boss Effects Toggle Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(Outline) });

    public static GameObject showLobbyButtonTextObj = new GameObject("Show Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject hideLobbyButtonTextObj = new GameObject("Hide Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject hostLobbyButtonTextObj = new GameObject("Host Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject lobbyButtonTextObj = new GameObject("Lobby Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject joinLobbyButtonTextObj = new GameObject("Join Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject backLobbyButtonTextObj = new GameObject("Back Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject startGameButtonTextObj = new GameObject("Start Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });

    public static GameObject myHeartsObj = new GameObject("My Hearts", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject foeHeartsObj = new GameObject("Foe Hearts", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    public static GameObject overrideWaitingButtonObj = new GameObject("Override Button", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button) });
    private static GameObject overrideWaitingButtonTextObj = new GameObject("Override Text", new System.Type[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI) });
    #endregion
    #region Organized Lists
    static List<GameObject> AllMultiplayerUI;
    static List<GameObject> Buttons;
    #endregion

    public static void Awake()
    {
        //Canvas Set Up
        Canvas canvas = MultiplayerCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject.DontDestroyOnLoad(MultiplayerCanvas);

        //Other
        AllMultiplayerUI = typeof(CursedUI).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(GameObject)).Select(field => (GameObject)field.GetValue(null)).Where(GO => GO != null).ToList();
        Buttons = AllMultiplayerUI.Where(GO => GO.GetComponent<Button>() != null).ToList();

        SetUIHeirarchy();
        SetUIAppearance();
        SetButtonCallbacks();

        HideAllUI();

        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        IEnumerator UpdateUI()
        {
            while(true)
            {
                Vector2 testSize = new Vector2(Screen.width, Screen.height);

                if (screenSize != testSize)
                {
                    screenSize = testSize;
                    SetUIAppearance();
                    Log.LogInfo("Screen Size Changed");
                }
                yield return null;
            }
        }

        Host.StartCoroutine(UpdateUI());
    }

    static void SetUIHeirarchy()
    {
        //Parenting
        inputFieldTextObj.transform.SetParent(lobbyNameInputFieldObj.transform, false);
        inputFieldPlaceholderObj.transform.SetParent(lobbyNameInputFieldObj.transform, false);
        joinLobbyButtonObj.transform.SetParent(lobbyNameInputFieldObj.transform, false);
        scrollViewObj.transform.SetParent(lobbyMenuObj.transform, false);
        lobbyNameInputFieldObj.transform.SetParent(lobbyMenuObj.transform, false);
        backButtonObj.transform.SetParent(lobbyMenuObj.transform, false);
        lobbyMenuObj.transform.SetParent(MultiplayerCanvas.transform, false);
        hostButtonObj.transform.SetParent(MultiplayerCanvas.transform, false);
        startGameButtonObj.transform.SetParent(MultiplayerCanvas.transform, false);
        lobbyButtonObj.transform.SetParent(MultiplayerCanvas.transform, false);
        showLobbyButtonObj.transform.SetParent(MultiplayerCanvas.transform, false);
        hideLobbyButtonObj.transform.SetParent(MultiplayerCanvas.transform, false);
        lobbyIDBackgroundObj.transform.SetParent(MultiplayerCanvas.transform, false);
        lobbyIDObj.transform.SetParent(lobbyIDBackgroundObj.transform, false);
        bossEffectsToggleObj.transform.SetParent(lobbyIDObj.transform, false);
        waitingTextObj.transform.SetParent(MultiplayerCanvas.transform, false);
        menuButtonCoverObj.transform.SetParent(MultiplayerCanvas.transform, false);
        //Text Objects
        showLobbyButtonTextObj.transform.SetParent(showLobbyButtonObj.transform, false);
        hideLobbyButtonTextObj.transform.SetParent(hideLobbyButtonObj.transform, false);
        hostLobbyButtonTextObj.transform.SetParent(hostButtonObj.transform, false);
        lobbyButtonTextObj.transform.SetParent(lobbyButtonObj.transform, false);
        joinLobbyButtonTextObj.transform.SetParent(joinLobbyButtonObj.transform, false);
        backLobbyButtonTextObj.transform.SetParent(backButtonObj.transform, false);
        noBossEffectsTextObj.transform.SetParent(bossEffectsToggleObj.transform, false);
        startGameButtonTextObj.transform.SetParent(startGameButtonObj.transform, false);
        //In-Game UI
        myHeartsObj.transform.SetParent(MultiplayerCanvas.transform, false);
        foeHeartsObj.transform.SetParent(MultiplayerCanvas.transform, false);
        overrideWaitingButtonObj.transform.SetParent(MultiplayerCanvas.transform, false);
        overrideWaitingButtonTextObj.transform.SetParent(overrideWaitingButtonObj.transform, false);

        //Canvas Stuff
        Image canvasImage = MultiplayerCanvas.GetComponent<Image>();
        if (canvasImage != null)
        {
            canvasImage.color = new UnityEngine.Color(0, 0, 0, 0);
            canvasImage.raycastTarget = true;
        }
        MultiplayerCanvas.GetComponent<Canvas>().sortingLayerID = SortingLayer.layers.Count() - 1;
        MultiplayerCanvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        try
        {
            MultiplayerCanvas.GetComponent<CanvasScaler>().referenceResolution = new Vector2(Screen.width * 2, Screen.height * 2);
            MultiplayerCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
        }
        catch (System.Exception e)
        {
            Log.LogError(e);
        }
        MultiplayerCanvas.GetComponent<Canvas>().sortingOrder = 999;
        MultiplayerCanvas.GetComponent<Image>().enabled = false;
    }
    static void SetUIAppearance()
    {
        MultiplayerCanvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        MultiplayerCanvas.GetComponent<CanvasScaler>().referenceResolution = new Vector2(Screen.width, Screen.height);

        #region Text Stuff
        RectTransform lobbyIDRect = lobbyIDObj.GetComponent<RectTransform>();
        if (lobbyIDRect != null)
        {
            lobbyIDRect.localPosition = new Vector3(0, 0, 0);
            lobbyIDRect.sizeDelta = new Vector2(800, 150);
        }
        TextMeshProUGUI lobbyIDText = lobbyIDObj.GetComponent<TextMeshProUGUI>();
        if (lobbyIDText != null)
        {
            lobbyIDText.color = new Color32(255, 255, 255, 255);
            lobbyIDText.fontSize = 80;
            lobbyIDText.alignment = TextAlignmentOptions.Center;
        }
        RectTransform lobbyIDBackgroundRect = lobbyIDBackgroundObj.GetComponent<RectTransform>();
        if (lobbyIDBackgroundRect != null)
        {
            lobbyIDBackgroundRect.localPosition = new Vector3(0, Screen.height / 4, 0);
            lobbyIDBackgroundRect.sizeDelta = new Vector2(800, 150);
        }
        Image lobbyIDBackgroundImg = lobbyIDBackgroundObj.GetComponent<Image>();
        if (lobbyIDBackgroundImg != null)
        {
            lobbyIDBackgroundImg.color = new UnityEngine.Color(0.1f, 0.1f, 0.1f, 1);
        }
        RectTransform waitingTextRect = waitingTextObj.GetComponent<RectTransform>();
        if (waitingTextRect != null)
        {
            waitingTextRect.localPosition = new Vector3(0, 0);
            waitingTextRect.sizeDelta = new Vector2(500, 100);
        }
        TextMeshProUGUI waitingText = waitingTextObj.GetComponent<TextMeshProUGUI>();
        if (waitingText != null)
        {
            waitingText.text = "WAITING FOR OPPONENT...";
            waitingText.autoSizeTextContainer = true;
            waitingText.alignment = TextAlignmentOptions.Center;
        }


        TextMeshProUGUI showLobbyButtonText = showLobbyButtonTextObj.GetComponent<TextMeshProUGUI>();
        if (showLobbyButtonText != null)
        {
            showLobbyButtonText.text = "OPEN";
            showLobbyButtonText.alignment = TextAlignmentOptions.Center;
        }
        TextMeshProUGUI hideLobbyButtonText = hideLobbyButtonTextObj.GetComponent<TextMeshProUGUI>();
        if (hideLobbyButtonText != null)
        {
            hideLobbyButtonText.text = "CLOSE";
            hideLobbyButtonText.alignment = TextAlignmentOptions.Center;
        }
        TextMeshProUGUI hostLobbyButtonText = hostLobbyButtonTextObj.GetComponent<TextMeshProUGUI>();
        if (hostLobbyButtonText != null)
        {
            hostLobbyButtonText.text = "HOST";
            hostLobbyButtonText.fontSize = 80;
            hostLobbyButtonText.alignment = TextAlignmentOptions.Center;
        }
        TextMeshProUGUI lobbyButtonText = lobbyButtonTextObj.GetComponent<TextMeshProUGUI>();
        if (lobbyButtonText != null)
        {
            lobbyButtonText.text = "JOIN";
            lobbyButtonText.fontSize = 85;
            lobbyButtonText.alignment = TextAlignmentOptions.Center;
        }
        TextMeshProUGUI joinLobbyButtonText = joinLobbyButtonTextObj.GetComponent<TextMeshProUGUI>();
        if (joinLobbyButtonText != null)
        {
            joinLobbyButtonText.text = "ENTER";
            joinLobbyButtonText.fontSize = 75;
            joinLobbyButtonText.alignment = TextAlignmentOptions.Center;
        }
        TextMeshProUGUI backLobbyButtonText = backLobbyButtonTextObj.GetComponent<TextMeshProUGUI>();
        if (backLobbyButtonText != null)
        {
            backLobbyButtonText.text = "LEAVE";
            backLobbyButtonText.fontSize = 40;
            backLobbyButtonText.alignment = TextAlignmentOptions.Center;
        }

        TextMeshProUGUI overrideWaitingButtonText = overrideWaitingButtonTextObj.GetComponent<TextMeshProUGUI>();
        if (overrideWaitingButtonText != null)
        {
            overrideWaitingButtonText.text = "OVERRIDE";
            overrideWaitingButtonText.color = Color.black;
            overrideWaitingButtonText.fontSize = 14;
            overrideWaitingButtonText.alignment = TextAlignmentOptions.Center;
        }

        RectTransform noBossEffectsTextRect = noBossEffectsTextObj.GetComponent<RectTransform>();
        if (noBossEffectsTextRect != null)
        {
            noBossEffectsTextRect.localPosition = new Vector3(-175, 0, 0);
            noBossEffectsTextRect.sizeDelta = new Vector3(500, 50);
        }
        TextMeshProUGUI noBossEffectsText = noBossEffectsTextObj.GetComponent<TextMeshProUGUI>();
        if (noBossEffectsText != null)
        {
            noBossEffectsText.text = "BOSS EFFECTS: ";
            noBossEffectsText.color = Color.black;
            noBossEffectsText.autoSizeTextContainer = true;
            noBossEffectsText.alignment = TextAlignmentOptions.Center;
        }
        #endregion
        #region Buttons Appearance
        RectTransform showLobbyButtonRect = showLobbyButtonObj.GetComponent<RectTransform>();
        if (showLobbyButtonRect != null)
        {
            showLobbyButtonRect.anchorMin = new Vector2(0f, 1f);
            showLobbyButtonRect.anchorMax = new Vector2(0f, 1f);
            showLobbyButtonRect.pivot = new Vector2(0f, 1f);
            showLobbyButtonRect.anchoredPosition = new Vector2(25, -25);
            showLobbyButtonRect.sizeDelta = new Vector2(Screen.width / 10f, Screen.height / 10f);
        }
        RectTransform hideLobbyButtonRect = hideLobbyButtonObj.GetComponent<RectTransform>();
        if (hideLobbyButtonRect != null)
        {
            hideLobbyButtonRect.anchorMin = new Vector2(0f, 1f);
            hideLobbyButtonRect.anchorMax = new Vector2(0f, 1f);
            hideLobbyButtonRect.pivot = new Vector2(0f, 1f);
            hideLobbyButtonRect.anchoredPosition = new Vector2(25, -25);
            hideLobbyButtonRect.sizeDelta = new Vector2(Screen.width / 10f, Screen.height / 10f);
        }
        RectTransform hostButtonRect = hostButtonObj.GetComponent<RectTransform>();
        if (hostButtonRect != null)
        {
            hostButtonRect.localPosition = new Vector3(0, Screen.height / 10, 0);
            hostButtonRect.sizeDelta = new Vector2(300, 150);
        }
        Image hostButtonImg = hostButtonObj.GetComponent<Image>();
        if (hostButtonImg != null)
        {
            hostButtonImg.color = new UnityEngine.Color(0.2f, 0.2f, 0.2f, 1f);
        }
        RectTransform hostTextRect = hostLobbyButtonTextObj.GetComponent<RectTransform>();
        if (hostTextRect != null)
        {
            hostTextRect.sizeDelta = new Vector2(300, 150);
        }
        RectTransform startButtonRect = startGameButtonObj.GetComponent<RectTransform>();
        if (startButtonRect != null)
        {
            startButtonRect.localPosition = new Vector3(0, -Screen.height / 10, 0);
            startButtonRect.sizeDelta = new Vector2(300, 150);
        }
        Image startButtonImg = startGameButtonObj.GetComponent<Image>();
        if (startButtonImg != null)
        {
            startButtonImg.color = new UnityEngine.Color(0.2f, 0.2f, 0.2f, 1f);
        }
        RectTransform startTextRect = startGameButtonTextObj.GetComponent<RectTransform>();
        if (startTextRect != null)
        {
            startTextRect.sizeDelta = new Vector2(300, 150);
        }
        RectTransform lobbyButtonRect = lobbyButtonObj.GetComponent<RectTransform>();
        if (lobbyButtonRect != null)
        {
            lobbyButtonRect.localPosition = new Vector3(0, -1 * Screen.height / 10, 0);
            lobbyButtonRect.sizeDelta = new Vector2(300, 150);
        }
        Image lobbyButtonImg = lobbyButtonObj.GetComponent<Image>();
        if (lobbyButtonImg != null)
        {
            lobbyButtonImg.color = new UnityEngine.Color(0.2f, 0.2f, 0.2f, 1f);
        }
        RectTransform lobbyTextRect = lobbyButtonTextObj.GetComponent<RectTransform>();
        if (lobbyTextRect != null)
        {
            lobbyTextRect.sizeDelta = new Vector2(300, 150);
        }
        RectTransform backButtonRect = backButtonObj.GetComponent<RectTransform>();
        if (backButtonRect != null)
        {
            backButtonRect.localPosition = new Vector3(-1 * Screen.width * 3 / 8, -1 * Screen.height * 3 / 8, 0);
            backButtonRect.sizeDelta = new Vector2(150, 70);
        }
        Image backButtonImg = backButtonObj.GetComponent<Image>();
        if (backButtonImg != null)
        {
            backButtonImg.color = new UnityEngine.Color(0.2f, 0.2f, 0.2f, 1f);
        }
        RectTransform inputFieldRect = lobbyNameInputFieldObj.GetComponent<RectTransform>();
        if (inputFieldRect != null)
        {
            inputFieldRect.localPosition = new Vector3(0, 200, 0);
            inputFieldRect.sizeDelta = new Vector2(800, 150);
        }
        RectTransform joinButtonRect = joinLobbyButtonObj.GetComponent<RectTransform>();
        if (joinButtonRect != null)
        {
            joinButtonRect.localPosition = new Vector3(0, -150, 0);
            joinButtonRect.sizeDelta = new Vector2(250, 100);
        }
        Image joinButtonImage = joinLobbyButtonObj.GetComponent<Image>();
        if (joinButtonImage != null)
        {
            joinButtonImage.color = new UnityEngine.Color(0.2f, 0.2f, 0.2f, 1f);
        }
        TextMeshProUGUI joinButtonText = joinLobbyButtonObj.GetComponent<TextMeshProUGUI>();
        if (joinButtonText != null)
        {
            joinButtonText.text = "JOIN LOBBY";
            joinButtonText.color = new UnityEngine.Color(1, 1, 1, 1);
            joinButtonText.alignment = TextAlignmentOptions.Center;
        }
        RectTransform overrideWaitingButtonRect = overrideWaitingButtonObj.GetComponent<RectTransform>();
        if (overrideWaitingButtonRect != null)
        {
            overrideWaitingButtonRect.localPosition = new Vector3(Screen.width * 7 / 16, Screen.height * 7 / 16, 0);
            overrideWaitingButtonRect.sizeDelta = new Vector2(100, 25);
        }
        RectTransform overrideWaitingButtonTextRect = overrideWaitingButtonTextObj.GetComponent<RectTransform>();
        if (overrideWaitingButtonTextRect != null)
        {
            overrideWaitingButtonTextRect.localPosition = Vector3.zero;
            overrideWaitingButtonTextRect.sizeDelta = overrideWaitingButtonRect.sizeDelta;
        }
        RectTransform bossEffectToggleRect = bossEffectsToggleObj.GetComponent<RectTransform>();
        if (bossEffectToggleRect != null)
        {
            bossEffectToggleRect.localPosition = new Vector3(Screen.width * 7 / 16, Screen.height / 10 * 1.75f, 0);
            bossEffectToggleRect.sizeDelta = new Vector2(50, 50);
        }
        #endregion
        #region Other Appearance Stuff
        RectTransform scrollViewRect = scrollViewObj.GetComponent<RectTransform>();
        if (scrollViewRect != null)
        {
            scrollViewRect.localPosition = new Vector3(0, 0, 0);
            scrollViewRect.sizeDelta = new Vector2(Screen.width, Screen.height);
        }
        Image scrollViewImg = scrollViewObj.GetComponent<Image>();
        if (scrollViewImg != null)
        {
            scrollViewImg.color = new UnityEngine.Color(0.25f, 0.25f, 0.25f, 0.95f);
        }
        RectTransform menuButtonCoverRect = menuButtonCoverObj.GetComponent<RectTransform>();
        if (menuButtonCoverRect != null)
        {
            menuButtonCoverRect.localPosition = new Vector3(-3 * Screen.width / 8, -7 * Screen.height / 16, 0);
            menuButtonCoverRect.sizeDelta = new Vector2(4 * Screen.width / 19, Screen.height / 10);
        }
        Image menuButtonCoverImg = menuButtonCoverObj.GetComponent<Image>();
        if (menuButtonCoverImg != null)
        {
            menuButtonCoverImg.color = new UnityEngine.Color(0, 0, 0, 0);
        }
        #endregion
        #region Input Field
        Image inputFieldImage = lobbyNameInputFieldObj.GetComponent<Image>();
        if (inputFieldImage != null)
        {
            inputFieldImage.color = new UnityEngine.Color(0.15f, 0.15f, 0.15f, 0.9f);
        }
        TMP_InputField inputField = lobbyNameInputFieldObj.GetComponent<TMP_InputField>();
        if (inputField != null)
        {
            // Setup text component
            inputFieldTextObj.transform.localScale = Vector3.one;
            RectTransform textRect = inputFieldTextObj.GetComponent<RectTransform>();
            if (textRect != null)
            {
                inputFieldRect.localPosition = new Vector3(0, 2 * Screen.height / 10, 0);
                inputFieldRect.sizeDelta = new Vector2(800, 150);
            }
            TextMeshProUGUI textComponent = inputFieldTextObj.GetComponent<TextMeshProUGUI>();
            if (textComponent != null)
            {
                textComponent.color = new UnityEngine.Color(1, 1, 1, 1);
                textComponent.alignment = TextAlignmentOptions.Center;
                textComponent.fontSize = 100;
            }

            // Setup placeholder component
            inputFieldPlaceholderObj.transform.localScale = Vector3.one;
            RectTransform placeholderRect = inputFieldPlaceholderObj.GetComponent<RectTransform>();
            if (placeholderRect != null)
            {
                inputFieldRect.localPosition = new Vector3(0, 1 * Screen.height / 10, 0);
                inputFieldRect.sizeDelta = new Vector2(800, 150);
                placeholderRect.sizeDelta = inputFieldRect.sizeDelta;
            }
            TextMeshProUGUI placeholder = inputFieldPlaceholderObj.GetComponent<TextMeshProUGUI>();
            if (placeholder != null)
            {
                placeholder.text = "ENTER LOBBY ID";
                placeholder.color = new UnityEngine.Color(0.7f, 0.7f, 0.7f, 0.5f);
                placeholder.alignment = TextAlignmentOptions.Center;
                placeholder.fontSize = 80;
            }

            // Setup input field properties
            inputField.textComponent = textComponent;
            inputField.placeholder = placeholder;
            inputField.caretColor = new UnityEngine.Color(1, 1, 1, 1);
            inputField.caretWidth = 1;
            inputField.selectionColor = new UnityEngine.Color(0.65f, 0.8f, 1, 0.75f);
        }
        #endregion
        #region In-Game UI
        RectTransform myHeartsRect = myHeartsObj.GetComponent<RectTransform>();
        if (myHeartsRect != null)
        {
            myHeartsRect.localPosition = new Vector3(6.75f * Screen.width / 19, Screen.height / 2 - 55, 0);
            myHeartsRect.sizeDelta = new Vector2(100, 50);

            myHeartsObj.GetComponent<TextMeshProUGUI>().autoSizeTextContainer = true;
            foeHeartsObj.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Center;
        }
        RectTransform foeHeartsRect = foeHeartsObj.GetComponent<RectTransform>();
        if (foeHeartsRect != null)
        {
            foeHeartsRect.localPosition = new Vector3(-6.6f * Screen.width / 19, Screen.height / 2 - 45, 0);
            foeHeartsRect.sizeDelta = new Vector2(100, 50);

            foeHeartsObj.GetComponent<TextMeshProUGUI>().autoSizeTextContainer = true;
            foeHeartsObj.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Center;
        }
        #endregion
    }
    static void SetButtonCallbacks()
    {
        showLobbyButtonObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            HideAllUI();

            hideLobbyButtonObj.RecursiveSetActive(true);
            lobbyMenuObj.SetActive(true);
            scrollViewObj.SetActive(true);

            if(LobbyData.lobbyId == CSteamID.Nil)
            {
                hostButtonObj.RecursiveSetActive(true);
                lobbyButtonObj.RecursiveSetActive(true);
            }
            else
            {
                lobbyIDBackgroundObj.RecursiveSetActive(true);
                lobbyIDObj.SetActive(true);
                backButtonObj.SetActive(true);

                if(LobbyData.playerInfos.FirstOrDefault(p => p.data.amOwner).data?.isHost ?? false)
                {
                    startGameButtonObj.RecursiveSetActive(true);
                }
            }
        });
        hideLobbyButtonObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            HideAllUI();

            showLobbyButtonObj.RecursiveSetActive(true);
        });
        hostButtonObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            CursedNetworking.HostLobby();
            hostButtonObj.SetActive(false);
            lobbyButtonObj.SetActive(false);
            lobbyIDBackgroundObj.RecursiveSetActive(true);
            lobbyIDObj.SetActive(true);
            backButtonObj.SetActive(true);
        });
        lobbyButtonObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            hostButtonObj.SetActive(false);
            lobbyButtonObj.SetActive(false);
            backButtonObj.SetActive(true);
            lobbyNameInputFieldObj.RecursiveSetActive(true);
        });
        joinLobbyButtonObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            string lobbyCode = inputFieldTextObj.GetComponent<TextMeshProUGUI>().text;

            CursedNetworking.TryJoinLobby();
        });
        backButtonObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            RpcCalls.LeaveLobby(SteamFriends.GetPersonaName(), LobbyData.playerInfos.FirstOrDefault(p => p.data.amOwner).data?.isHost == true ? "Host" : "Other");

            HideAllUI();

            hideLobbyButtonObj.RecursiveSetActive(true);
            lobbyMenuObj.SetActive(true);
            scrollViewObj.SetActive(true);
            hostButtonObj.RecursiveSetActive(true);
            lobbyButtonObj.RecursiveSetActive(true);
        });
        startGameButtonObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            try
            {
                CursedData hostData = LobbyData.playerInfos.FirstOrDefault(p => p.data.isHost).data;
                CursedData otherData = LobbyData.playerInfos.FirstOrDefault(p => (!p.data.isHost && !p.data.isSpectating) || true).data;

                if (LobbyData.crownLevel == 0) LobbyData.crownLevel = 1;

                if (hostData == null)
                {
                    Log.LogWarning("Error: No Host");
                    return;
                }
                if (otherData == null)
                {
                    Log.LogWarning("Error: Other Player Doesn't Exist");
                    return;
                }

                RpcCalls.StartGame(hostData.ToString(), otherData.ToString(), LobbyData.crownLevel.ToString());
            }
            catch(System.Exception e)
            {
                Log.LogError(e);
            }
        });
    }

    //==============================PATCHES FOR ACTIVATING UI=============================
    [HarmonyPatch(typeof(TransitionController), "TransitionToNewScene")]
    public static class DeactivateAllOnSceneChange
    {
        public static void Prefix()
        {
            HideAllUI();
        }
    }
    
    [HarmonyPatch(typeof(MainMenuOptionsController), "Start")]
    public static class ActivateOpenLobbyButton
    {
        public static void Postfix()
        {
            showLobbyButtonObj.RecursiveSetActive(true);
        }
    }
    

    //=====================================OTHER========================================
    public static void HideAllUI()
    {
        foreach (GameObject obj in AllMultiplayerUI)
        {
            if (AllMultiplayerUI.IndexOf(obj) > 1)
            {
                obj.SetActive(false);
            }
        }
    }
}
