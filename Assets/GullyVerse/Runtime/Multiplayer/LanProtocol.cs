using System;
using GullyVerse.Cricket;
using UnityEngine;

namespace GullyVerse.Multiplayer
{
    [Serializable]
    internal sealed class LanMessage
    {
        public string type, room, name, token, notice;
        public int version, sequence, player, target, match, tick, phase, delivery, batter, bowler, owner, challenger;
        public float x, z, yaw, speed;
        public bool jump, wave, walk, sprint, paused, ready, battingVisible;
        public int firstReady, secondReady;
        public StreetOptions options;
        public CricketAction action;
        public LanAvatar[] avatars;
        public Vector3 ball;
        public Vector3[] fielders;
        public StreetMatchSnapshot score;
        public StreetDeliveryEvent committed;
        public int shot, length, swingTick, releaseTick;
        public float aim, power;
    }

    [Serializable]
    internal struct LanAvatar
    {
        public int id, wave, acknowledged;
        public string name;
        public Vector3 position;
        public float yaw, speed;
        public bool grounded, connected;
    }

    internal static class LanProtocol
    {
        public const int Version = 1;
        public const int Port = 27461;
        public const int TickRate = 60;
        public const int SnapshotInterval = 4;
        public const int MaxPlayers = 4;
        public const int MaxFrame = 8192;
        public static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
