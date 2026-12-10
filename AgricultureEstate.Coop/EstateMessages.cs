using System;
using Common.Messaging;
using ProtoBuf;

namespace AgricultureEstate.Coop
{
    // Coop registers every [ProtoContract] type of the loaded assemblies by a hash of its full name,
    // and both machines run the same AgricultureEstate build, so these names must not change.

    /// <summary>A Coop guest's estate request to the host; the bytes are an encoded <c>EstateRequest</c>.</summary>
    [ProtoContract(SkipConstructor = true)]
    public sealed class AgricultureEstateRequest : ICommand
    {
        /// <summary>The encoded request.</summary>
        [ProtoMember(1)]
        public byte[] Data { get; set; } = Array.Empty<byte>();
    }

    /// <summary>The host's estate update for one Coop guest; the bytes are an encoded <c>EstateUpdate</c>.</summary>
    [ProtoContract(SkipConstructor = true)]
    public sealed class AgricultureEstateUpdate : IEvent
    {
        /// <summary>The encoded update.</summary>
        [ProtoMember(1)]
        public byte[] Data { get; set; } = Array.Empty<byte>();
    }
}
