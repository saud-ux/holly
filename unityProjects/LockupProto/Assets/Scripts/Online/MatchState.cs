using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.Online
{
    public enum PartPlace : byte { None, World, Held, Installed }

    /// <summary>Where one part or finished PC is. It never says that a part was sabotaged, because everyone receives it.</summary>
    public struct PartState : INetworkSerializable, IEquatable<PartState>
    {
        public PartPlace place;
        /// <summary>The slot of the player holding it, or the number of the bench it is installed in.</summary>
        public byte owner;
        public byte benchSlot;
        public Vector3 position;
        public Quaternion rotation;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref place);
            if (place == PartPlace.Held || place == PartPlace.Installed) serializer.SerializeValue(ref owner);
            if (place == PartPlace.Installed) serializer.SerializeValue(ref benchSlot);
            if (place == PartPlace.World)
            {
                serializer.SerializeValue(ref position);
                serializer.SerializeValue(ref rotation);
            }
        }

        public bool Equals(PartState other)
        {
            return place == other.place && owner == other.owner && benchSlot == other.benchSlot
                && (position - other.position).sqrMagnitude < 0.0001f && Quaternion.Angle(rotation, other.rotation) < 1f;
        }
    }

    /// <summary>One player of a running match, in slot order. Roles are left out on purpose.</summary>
    public struct MatchPlayer : INetworkSerializable, IEquatable<MatchPlayer>
    {
        public ulong clientId;
        public FixedString64Bytes name;
        public byte character;
        public bool isAlive;
        /// <summary>That they voted in this meeting. Who they voted for stays with the host.</summary>
        public bool hasVoted;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref clientId);
            serializer.SerializeValue(ref name);
            serializer.SerializeValue(ref character);
            serializer.SerializeValue(ref isAlive);
            serializer.SerializeValue(ref hasVoted);
        }

        public bool Equals(MatchPlayer other)
        {
            return clientId == other.clientId && name.Equals(other.name) && character == other.character && isAlive == other.isAlive
                && hasVoted == other.hasVoted;
        }
    }

    public struct MatchStatus : INetworkSerializable, IEquatable<MatchStatus>
    {
        public int matchId;
        public GamePhase phase;
        public bool powerOnline;
        /// <summary>Server time at which the match runs out, so clients count down without being told every second.</summary>
        public double endsAt;
        /// <summary>Server time at which the meeting ends or, between meetings, the button works again. 0 when neither is waited for.</summary>
        public double meetingClockEndsAt;
        public byte deliveredPCs;
        public byte impostorCount;
        /// <summary>How far voices carry, as set by the host.</summary>
        public byte voiceMeters;
        /// <summary>What everyone wears, as picked by the host.</summary>
        public CrewTheme crewTheme;
        /// <summary>What kind of figures everyone is, as picked by the host.</summary>
        public CrewStyle crewStyle;
        /// <summary>One bit per server rack that has received its PC.</summary>
        public uint filledRacks;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref matchId);
            serializer.SerializeValue(ref phase);
            serializer.SerializeValue(ref powerOnline);
            serializer.SerializeValue(ref endsAt);
            serializer.SerializeValue(ref meetingClockEndsAt);
            serializer.SerializeValue(ref deliveredPCs);
            serializer.SerializeValue(ref impostorCount);
            serializer.SerializeValue(ref voiceMeters);
            serializer.SerializeValue(ref crewTheme);
            serializer.SerializeValue(ref crewStyle);
            serializer.SerializeValue(ref filledRacks);
        }

        public bool Equals(MatchStatus other)
        {
            return matchId == other.matchId && phase == other.phase && powerOnline == other.powerOnline && endsAt.Equals(other.endsAt)
                && meetingClockEndsAt.Equals(other.meetingClockEndsAt) && deliveredPCs == other.deliveredPCs && impostorCount == other.impostorCount && voiceMeters == other.voiceMeters
                && crewTheme == other.crewTheme && crewStyle == other.crewStyle && filledRacks == other.filledRacks;
        }
    }

    /// <summary>What only one player may know. Technicians get their role and nothing else.</summary>
    public struct PlayerSecret : INetworkSerializable, IEquatable<PlayerSecret>
    {
        public int matchId;
        public PlayerRole role;
        /// <summary>One bit per player slot that is an impostor.</summary>
        public ushort impostors;
        /// <summary>One bit per sabotaged part.</summary>
        public uint sabotagedParts;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref matchId);
            serializer.SerializeValue(ref role);
            serializer.SerializeValue(ref impostors);
            serializer.SerializeValue(ref sabotagedParts);
        }

        public bool Equals(PlayerSecret other)
        {
            return matchId == other.matchId && role == other.role && impostors == other.impostors && sabotagedParts == other.sabotagedParts;
        }
    }
}
