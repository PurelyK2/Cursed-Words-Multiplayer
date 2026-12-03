using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Multiplayer;

[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public class CustomRpcAttribute : Attribute
{
    public uint RpcId { get; }
    public bool RunLocally { get; }

    public CustomRpcAttribute(uint rpcId, bool runLocally = true)
    {
        RpcId = rpcId;
        RunLocally = runLocally;
    }
}


public enum MultiplayerRPCs
{
    Test
}