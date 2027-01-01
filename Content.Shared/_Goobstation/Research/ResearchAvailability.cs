// SPDX-License-Identifier: GAG-1.0

using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared.Research;

[Serializable, NetSerializable]
public enum ResearchAvailability : byte
{
    Researched,
    Available,
    PrereqsMet,
    Unavailable
}
