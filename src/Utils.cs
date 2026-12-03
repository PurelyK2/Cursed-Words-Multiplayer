using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

namespace Multiplayer;

public static class Utils
{
    public static void RecursiveSetActive(this GameObject obj, bool setActive)
    {
        Transform[] allTransforms = obj.GetComponentsInChildren<Transform>(true);

        foreach (Transform t in allTransforms)
        {
            t.gameObject.SetActive(setActive);
        }
    }
}
