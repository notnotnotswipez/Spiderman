using Il2CppSLZ.Marrow.Interaction;
using LabFusion.Data;
using LabFusion.Data.Serializables;
using LabFusion.Network;
using LabFusion.Network.Serialization;
using LabFusion.SDK.Modules;
using Spiderman.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Spiderman.Module
{
    public class WebshooterUpdateData : INetSerializable
    {
        public byte playerId;
        public Handedness handedness;
        public float distance;

        public int? GetSize()
        {
            return sizeof(byte)
                + sizeof(byte)
                + sizeof(float);
        }


        public void Serialize(INetSerializer serializer)
        {
            serializer.SerializeValue(ref playerId);
            serializer.SerializeValue(ref handedness);
            serializer.SerializeValue(ref distance);
        }
    }

    public class WebshooterUpdateMessage : ModuleMessageHandler
    {
        protected override void OnHandleMessage(ReceivedMessage received)
        {
            WebshooterUpdateData data = received.ReadData<WebshooterUpdateData>();

            if (SpidermanModule.repShootManagers.ContainsKey(data.playerId))
            {
                WebShootManager webShootManager = SpidermanModule.repShootManagers[data.playerId];
                WebShooter targetWebShooter = webShootManager.GetWebShooter(data.handedness);

                if (targetWebShooter.joint) {
                    targetWebShooter.joint.SetLinearLimit(data.distance);
                }
            }
        }
    }
}
