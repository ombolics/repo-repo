using System;
using BetterUtilities.Core.Decoy;

namespace BetterUtilities.Core.Structures;

/// <summary>Where and how a structure stands. For a bridge the position is its near end, for a tower the middle of its foot.</summary>
public readonly struct StructurePose
{
    public const float BridgeLength = 4.2f;
    public const float BridgeWidth = 1.8f;

    /// <summary>Steepest ramp, in degrees up or down.</summary>
    public const float MaxSlope = 25f;

    public const float TowerWidth = 1.7f;
    public const float TowerHeight = 3.2f;

    /// <summary>Lower than this a tower is of no use.</summary>
    public const float MinTowerHeight = 1.2f;

    /// <summary>Room that a player needs between the platform and the ceiling.</summary>
    public const float HeadRoom = 1.7f;

    public StructurePose(StructureKind kind, Point3 position, float yaw, float slope, float height)
    {
        Kind = kind;
        Position = position;
        Yaw = yaw;
        Slope = slope;
        Height = height;
    }

    public StructureKind Kind { get; }

    public Point3 Position { get; }

    /// <summary>Compass direction in degrees.</summary>
    public float Yaw { get; }

    /// <summary>Bridge only: degrees, positive when the far end is higher.</summary>
    public float Slope { get; }

    /// <summary>Tower only: height of the platform.</summary>
    public float Height { get; }

    /// <summary>False for anything no honest player can ask for; also catches numbers that are not numbers.</summary>
    public bool IsSane => Position.IsFinite && Math.Abs(Yaw) <= 720f && Kind switch
    {
        StructureKind.Bridge => Math.Abs(Slope) <= MaxSlope + 0.5f,
        StructureKind.Tower => Height >= MinTowerHeight - 0.01f && Height <= TowerHeight + 0.01f,
        _ => false,
    };

    /// <summary>The highest platform that still leaves head room, or 0 if there is no room for a tower.</summary>
    /// <param name="ceiling">Free height above the ground.</param>
    public static float TowerHeightUnder(float ceiling)
    {
        float height = Math.Min(TowerHeight, ceiling - HeadRoom);
        return height >= MinTowerHeight ? height : 0f;
    }

    /// <summary>The slope between the two ends of a bridge, or null if it is too steep.</summary>
    /// <param name="rise">How much higher the far end lies, in metres.</param>
    public static float? SlopeFor(float rise)
    {
        double sine = rise / BridgeLength;
        if (!(Math.Abs(sine) < 1.0))
        {
            return null;
        }

        float slope = (float)(Math.Asin(sine) * 180.0 / Math.PI);
        return Math.Abs(slope) <= MaxSlope ? slope : null;
    }
}
