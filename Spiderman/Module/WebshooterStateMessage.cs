using Il2CppSLZ.Marrow.Interaction;
using LabFusion.Data;
using LabFusion.Data.Serializables;
using LabFusion.Network;
using LabFusion.Network.Serialization;
using LabFusion.SDK.Modules;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Spiderman.Module
{
    public class WebshooterStateData : INetSerializable
    {
        public byte playerId;
        public bool attach;
        public Handedness handedness;
        public GameObjectReference attachedBody;
        public Vector3 point;
        public float distance;
        public bool playSound = true;
        public bool showWeb = true;

        public int? GetSize()
        {
            return sizeof(byte)
                + sizeof(bool)
                + sizeof(byte)
                + attachedBody.GetSize()
                + sizeof(float) * 3
                + sizeof(float)
                + sizeof(bool)
                + sizeof(bool);
        }


        public void Serialize(INetSerializer serializer)
        {
            serializer.SerializeValue(ref playerId);
            serializer.SerializeValue(ref attach);
            serializer.SerializeValue(ref handedness);
            serializer.SerializeValue(ref attachedBody);
            serializer.SerializeValue(ref point);
            serializer.SerializeValue(ref distance);
            serializer.SerializeValue(ref playSound);
            serializer.SerializeValue(ref showWeb);
        }
    }

    public class WebshooterStateMessage : ModuleMessageHandler
    {
        protected override void OnHandleMessage(ReceivedMessage received)
        {
            WebshooterStateData data = received.ReadData<WebshooterStateData>();

            if (SpidermanModule.repShootManagers.ContainsKey(data.playerId))
            {
                WebShootManager webShootManager = SpidermanModule.repShootManagers[data.playerId];
                WebShooter targetWebShooter = webShootManager.GetWebShooter(data.handedness);

                if (data.attach)
                {
                    if (data.attachedBody.Type != GameObjectReference.ReferenceType.Null)
                    {
                        data.attachedBody.HookGameObjectFound(OnAttachTargetFound);
                    }
                    else {
                        OnAttachTargetFound(null);
                    }
                    

                    void OnAttachTargetFound(GameObject obj) {
                        Rigidbody rigidbody = null;

                        if (obj) {
                            rigidbody = obj.GetComponent<Rigidbody>();
                        }

                        targetWebShooter.AttachToPoint(data.point, rigidbody, data.distance);
                        if (rigidbody) {
                            targetWebShooter.joint.connectedAnchor = data.point;
                        }

                        if (data.playSound) {
                            targetWebShooter.PlaySound();
                        }

                        targetWebShooter.webLineRenderer.SetActive(data.showWeb);
                    }
                }
                else {
                    targetWebShooter.Release();
                }
            }
        }
    }
}
