using LabFusion.Entities;
using LabFusion.Marrow.Integration;
using LabFusion.Network;
using LabFusion.Player;
using LabFusion.SDK.Extenders;
using LabFusion.SDK.Messages;
using LabFusion.SDK.Modules;
using LabFusion.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Spiderman.Module
{
    public class SpidermanModule : LabFusion.SDK.Modules.Module
    {
        public override string Name => "SpidermanModule";
        public override string Author => "notnotnotswipez";
        public override Version Version => new Version("1.0.0");

        public override ConsoleColor Color => ConsoleColor.Red;

        public static Dictionary<byte, WebShootManager> repShootManagers = new Dictionary<byte, WebShootManager>();

        protected override void OnModuleRegistered()
        {
            ModuleMessageManager.RegisterHandler<WebshooterStateMessage>();
            ModuleMessageManager.RegisterHandler<WebshooterUpdateMessage>();

            NetworkPlayer.OnNetworkRigCreated += (netPlayer, rigManager) =>
            {
                if (!netPlayer.PlayerID.IsMe) {
                    if (repShootManagers.ContainsKey(netPlayer.PlayerID.SmallID)) {
                        repShootManagers[netPlayer.PlayerID.SmallID] = new WebShootManager(rigManager, false);
                    }
                    else {
                        repShootManagers.Add(netPlayer.PlayerID.SmallID, new WebShootManager(rigManager, false));
                    }
                }
            };

            MultiplayerHooking.OnPlayerLeft += (id) =>
            {
                repShootManagers.Remove(id.SmallID);
            };

            MultiplayerHooking.OnDisconnected += () =>
            {
                repShootManagers.Clear();
            };

            MultiplayerHooking.OnUpdate += () =>
            {
                foreach (var pair in repShootManagers) {
                    pair.Value.Update();
                }
            };

            WebShootManager.onLocalWebAttached += (pos, body, distance, handedness) =>
            {
                if (NetworkInfo.HasServer) {
                    GameObject target = null;

                    if (body) {
                        target = body.gameObject;
                        ImpactUtilities.OnHitRigidbody(body);
                    }

                    var data = new WebshooterStateData()
                    {
                        playerId = PlayerIDManager.LocalID,
                        point = pos,
                        attach = true,
                        distance = distance,
                        handedness = handedness,
                        attachedBody = new LabFusion.Data.Serializables.GameObjectReference(target),
                        playSound = SpidermanMainClass.playSounds,
                        showWeb = SpidermanMainClass.showWeb
                    };

                    MessageRelay.RelayModule<WebshooterStateMessage, WebshooterStateData>(data, CommonMessageRoutes.ReliableToOtherClients);

                    
                }
            };

            WebShootManager.onLocalWebDetached += (handedness) =>
            {
                if (NetworkInfo.HasServer)
                {
                    var data = new WebshooterStateData()
                    {
                        playerId = PlayerIDManager.LocalID,
                        point = Vector3.zero,
                        attach = false,
                        distance = 1,
                        handedness = handedness,
                        attachedBody = new LabFusion.Data.Serializables.GameObjectReference(null)
                    };

                    MessageRelay.RelayModule<WebshooterStateMessage, WebshooterStateData>(data, CommonMessageRoutes.ReliableToOtherClients);
                }
            };

            WebShootManager.onLocalWebDistanceChanged += (handedness, distance) =>
            {
                if (NetworkInfo.HasServer)
                {
                    var data = new WebshooterUpdateData()
                    {
                        playerId = PlayerIDManager.LocalID,
                        distance = distance,
                        handedness = handedness
                    };

                    MessageRelay.RelayModule<WebshooterUpdateMessage, WebshooterUpdateData>(data, CommonMessageRoutes.UnreliableToOtherClients);
                }
            };
        }

        protected override void OnModuleUnregistered()
        {

        }
    }
}
