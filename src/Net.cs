using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace VendingMachines
{
    internal sealed partial class Manager
    {
        const byte Code = 166;
        const string Tag = "CHOMP2";
        internal const int Return = 5, Knock = 6, Use = 7;

        static void Send(ReceiverGroup to, params object[] data)
        {
            if (SemiFunc.IsMultiplayer() && PhotonNetwork.InRoom)
                PhotonNetwork.RaiseEvent(Code, data, new RaiseEventOptions { Receivers = to }, SendOptions.SendReliable);
        }

        void Publish()
        {
            if (SemiFunc.IsMultiplayer()) {
                var parts = Wire.Pack(State);
                Send(ReceiverGroup.Others, Tag, State.Level, 0, parts[0], parts[1], parts[2]);
                Roll();
            }
        }

        // Host log: who runs the mod. Someone without it (or with an older version) sees no machine.
        readonly HashSet<int> answered = new HashSet<int>();
        float rollAt;
        bool rolled;
        void Roll()
        {
            if (rollAt == 0) { rollAt = Time.time + 25; return; }
            if (rolled || Time.time < rollAt) return;
            rolled = true;
            foreach (var p in PhotonNetwork.PlayerListOthers)
                if (!answered.Contains(p.ActorNumber))
                    Plugin.Log.LogWarning($"{p.NickName} has not answered: Vending Machines is missing or older than {Plugin.Version} there, so they see no machine.");
        }

        internal static int Local => SemiFunc.IsMultiplayer() ? PhotonNetwork.LocalPlayer.ActorNumber : 1;
        internal static PlayerAvatar Avatar(int actor)
        {
            if (!SemiFunc.IsMultiplayer()) return actor == 1 ? PlayerAvatar.instance : null;
            foreach (var p in SemiFunc.PlayerGetAll())
                if (p && p.photonView && p.photonView.Owner?.ActorNumber == actor) return p;
            return null;
        }

        void Request(int index, int action, int version)
        {
            if (Host) Act(Local, index, action, version);
            else Send(ReceiverGroup.MasterClient, Tag, State.Level, 1, index, action, version);
        }

        internal void Sound(Cue cue, Vector3 pos, int index = -1, PhysGrabObject swallowed = null)
        {
            int id = swallowed ? Prefabs.Id(swallowed) : 0;
            Send(ReceiverGroup.Others, Tag, State.Level, 2, (int)cue, pos, index, id);
            Play(cue, pos, index, swallowed);
        }

        void Play(Cue cue, Vector3 pos, int index, PhysGrabObject swallowed)
        {
            Sfx.Play(cue, pos);
            if (index < 0 || index >= views.Count || !views[index]) return;
            if (cue == Cue.Bang) views[index].Shake();
            if (swallowed) views[index].Gulp(swallowed);
        }

        public void OnEvent(EventData ev)
        {
            if (ev.Code != Code || !(ev.CustomData is object[] data) || data.Length < 4 ||
                !(data[0] is string tag) || tag != Tag || !(data[1] is int level) || !(data[2] is int op) ||
                !InLevel || !session || session != RoundDirector.instance || !PhotonNetwork.InRoom) return;
            try
            {
                if (Host)
                {
                    if (level != 0 && level == State.Level && op == 1 && data.Length == 6 &&
                        data[3] is int index && data[4] is int action && data[5] is int version)
                        Act(ev.Sender, index, action, version);
                    if (level != 0 && level == State.Level && op == 3 && data[3] is string theirs && answered.Add(ev.Sender))
                        Plugin.Log.LogInfo($"{PhotonNetwork.CurrentRoom.GetPlayer(ev.Sender)?.NickName} has the machines (Vending Machines {theirs}).");
                    return;
                }
                if (ev.Sender != PhotonNetwork.MasterClient?.ActorNumber) return;
                if (op == 0 && data.Length == 6 && data[3] is int[] ints && data[4] is float[] floats && data[5] is double[] times && (State.Level == 0 || State.Level == level))
                {
                    var snapshot = Wire.Unpack(level, ints, floats, times);
                    if (snapshot == null || snapshot.Machines.Count < views.Count) return;
                    if (State.Level == 0)
                    {
                        Plugin.Log.LogInfo($"Received {snapshot.Machines.Count} vending machine(s) from the host.");
                        Send(ReceiverGroup.MasterClient, Tag, level, 3, Plugin.Version);
                    }
                    State = snapshot;
                }
                if (op == 2 && level == State.Level && data.Length == 7 && data[3] is int cue &&
                    data[4] is Vector3 pos && data[5] is int machine && data[6] is int id)
                {
                    var pv = id > 0 ? PhotonView.Find(id) : null;
                    Play((Cue)cue, pos, machine, pv ? pv.GetComponent<PhysGrabObject>() : null);
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning(ex.Message); }
        }

        void Act(int actor, int index, int action, int revision)
        {
            if (!Host || !InLevel || GameDirector.instance.currentState != GameDirector.gameState.Main) return;
            var player = Avatar(actor);
            if (!player || player.deadSet || player.isDisabled || !player.localCamera || !player.physGrabber) return;
            var eye = player.localCamera.GetOverrideTransform();
            if (!eye) return;
            if (action == Use) { Consume(actor, player, eye, index); return; }
            if (index < 0 || index >= views.Count || action < 0 || action > Knock) return;
            var m = State.Machines[index];
            if (revision != m.Revision || !views[index].Reachable(eye.position, action)) return;
            if (action == Knock) { Thump(index); return; }
            if (m.Phase != Phase.Ready) return;
            if (action == Return)
            {
                if (m.Credit > 0) { Set(m, Phase.Returning); Sound(Cue.Printer, m.Pos); }
                return;
            }
            if (m.Stock[action] < 0) return;
            if (m.Credit < m.Prices[action]) { Set(m, Phase.Short); Sound(Cue.Buzz, m.Pos); return; }
            m.Slot = action;
            m.Hits = 0;
            m.JamNext = m.ForceJam || UnityEngine.Random.Range(0, 100) < ModConfig.Jam.Value;
            m.ForceJam = false;
            Set(m, Phase.Turning);
            Sound(Cue.Button, m.Pos);
            Sound(Cue.Whir, m.Pos);
        }
    }
}
