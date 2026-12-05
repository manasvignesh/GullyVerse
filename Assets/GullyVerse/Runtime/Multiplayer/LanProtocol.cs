using System;
using System.Net;
using GullyVerse.Cricket;
using UnityEngine;

namespace GullyVerse.Multiplayer
{
    [Serializable]
    internal sealed class LanMessage
    {
        public string type, room, name, token, notice, nonce;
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
    internal sealed class LanSnapshot
    {
        public string type = "snapshot";
        public int version = LanProtocol.Version;
        public int tick, owner, challenger, target, firstReady, secondReady, match, phase, delivery, batter, bowler;
        public StreetOptions options;
        public LanAvatar[] avatars;
        public StreetMatchSnapshot score;
        public bool paused;
        public Vector3 ball;
        public Vector3[] fielders;
        public int shot, swingTick, releaseTick;
        public float aim, power;
    }

    [Serializable]
    internal struct LanMovement
    {
        public string type, room;
        public int version, sequence;
        public float x, z, yaw;
        public bool walk, sprint, jump, wave;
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
        public const int Version = 2;
        public const int Port = 27461;
        public const int TickRate = 60;
        public const int SnapshotInterval = 4;
        public const int MaxPlayers = 4;
        public const int MaxFrame = 8192;
        public static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public static bool TrustedAddress(IPAddress address)
        {
            byte[] bytes = address.GetAddressBytes();
            return bytes.Length == 4 && (bytes[0] is 10 or 127 || bytes[0] == 192 && bytes[1] == 168 ||
                bytes[0] == 172 && bytes[1] is >= 16 and <= 31);
        }

        public static string GuestName(string name,int seat)
        {
            name = (name ?? "").Trim();
            if (name.Length is < 1 or > 20 || Array.Exists(name.ToCharArray(), c => !char.IsLetterOrDigit(c) && c is not (' ' or '-' or '_')))
                return $"Guest {seat}";
            return name;
        }
    }
}
