// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

/// <summary>
/// Configuration for sub-frame motion blur and anti-aliasing accumulation (HDRP).
/// </summary>
[Serializable]
public class AccumulationSettings
{
    public enum ShutterProfileType
    {
        Range = 0,
        Curve = 1
    }

    [SerializeField]
    private bool captureAccumulation;

    [SerializeField, Min(1)]
    private int samples = 1;

    [SerializeField]
    private float shutterInterval = 1.0f;

    [SerializeField]
    private ShutterProfileType shutterProfileType = ShutterProfileType.Range;

    [SerializeField]
    private AnimationCurve shutterProfileCurve = AnimationCurve.Constant(0.0f, 1.0f, 1.0f);

    [SerializeField]
    private float shutterFullyOpen = 0.25f;

    [SerializeField]
    private float shutterBeginsClosing = 0.75f;

    [SerializeField]
    private bool useSubPixelJitter = true;

    public bool CaptureAccumulation
    {
        get => captureAccumulation;
        set => captureAccumulation = value;
    }

    public int Samples
    {
        get => samples;
        set => samples = Mathf.Max(1, value);
    }

    public float ShutterInterval
    {
        get => shutterInterval;
        set => shutterInterval = Mathf.Clamp01(value);
    }

    public ShutterProfileType ShutterType
    {
        get => shutterProfileType;
        set => shutterProfileType = value;
    }

    public AnimationCurve ShutterProfileCurve
    {
        get => shutterProfileCurve ?? (shutterProfileCurve = AnimationCurve.Constant(0.0f, 1.0f, 1.0f));
        set => shutterProfileCurve = value;
    }

    public float ShutterFullyOpen
    {
        get => shutterFullyOpen;
        set => shutterFullyOpen = Mathf.Clamp01(value);
    }

    public float ShutterBeginsClosing
    {
        get => shutterBeginsClosing;
        set => shutterBeginsClosing = Mathf.Clamp01(value);
    }

    public bool UseSubPixelJitter
    {
        get => useSubPixelJitter;
        set => useSubPixelJitter = value;
    }

    internal float EvaluateShutterWeight(float normalizedSubFrame)
    {
        float t = Mathf.Clamp01(normalizedSubFrame);
        if (shutterProfileType == ShutterProfileType.Curve)
            return Mathf.Max(0.0f, ShutterProfileCurve.Evaluate(t));

        float open = Mathf.Clamp01(shutterFullyOpen);
        float close = Mathf.Clamp(shutterBeginsClosing, open, 1.0f);
        if (open > 0.0f && t < open)
            return t / open;
        if (close < 1.0f && t > close)
            return (1.0f - t) / (1.0f - close);
        return 1.0f;
    }
}
