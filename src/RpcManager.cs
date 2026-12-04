using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Steamworks;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Text;

namespace Multiplayer;

//AI Code, rewrite when I understand more?
public static class RpcManager
{
    public static bool doingRPC;

    public static readonly Dictionary<uint, MethodInfo> RegisteredRpcs = new();
    private static readonly Dictionary<MethodBase, uint> MethodToId = new();

    internal static bool IsHandlingIncomingRpc = false;

    public static void Initialize(Harmony harmony, Assembly modAssembly)
    {
        MethodInfo prefixMethod = typeof(RpcManager).GetMethod(
            nameof(InterceptRpcPrefix),
            BindingFlags.Static | BindingFlags.NonPublic
        );

        foreach (Type type in modAssembly.GetTypes())
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var attr = method.GetCustomAttribute<CursedRPCs>();
                if (attr == null) continue;

                RegisteredRpcs[attr.RpcId] = method;
                MethodToId[method] = attr.RpcId;

                harmony.Patch(method, prefix: new HarmonyMethod(prefixMethod));
            }
        }
    }

    private static bool InterceptRpcPrefix(MethodBase __originalMethod, object[] __args)
    {
        if (IsHandlingIncomingRpc) return true;

        if (!MethodToId.TryGetValue(__originalMethod, out uint rpcId)) return true;

        var attr = __originalMethod.GetCustomAttribute<CursedRPCs>();

        if (attr == null) return false;

        if (!doingRPC) CursedNetworking.SendRpcCall(rpcId, __args);

        return doingRPC;
    }
}
