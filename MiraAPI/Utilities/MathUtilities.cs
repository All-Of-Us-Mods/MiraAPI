using System;
using UnityEngine;

namespace MiraAPI.Utilities;

/// <summary>
/// Provides mathematical utility methods. It is recommended you use this class (along with <see cref="Math"/> and <see cref="MathF"/>) as an alternative to <see cref="Mathf"/> due to IL2CPP marshalling.
/// </summary>
public static class MathUtilities
{
    /// <summary>
    /// The value of Epsilon set by Unity. This is different from the value of epsilon in C#. While the distinction is not as important, it might be useful.
    /// </summary>
    public const float UnityEpsilon = 1.17549435E-38f;

    /// <summary>
    /// Linearly interpolates between two values, clamping the interpolant between 0 and 1.
    /// </summary>
    /// <param name="a">The starting value.</param>
    /// <param name="b">The ending value.</param>
    /// <param name="t">The interpolation value, automatically clamped to a 0 to 1 range.</param>
    /// <returns>The interpolated float.</returns>
    public static float Lerp(float a, float b, float t)
    {
        return a + ((b - a) * Clamp01(t));
    }

    /// <summary>
    /// Linearly interpolates between two values without clamping the interpolant.
    /// </summary>
    /// <param name="a">The starting value.</param>
    /// <param name="b">The ending value.</param>
    /// <param name="t">The interpolation value.</param>
    /// <returns>The interpolated float.</returns>
    public static float LerpUnclamped(float a, float b, float t)
    {
        return a + ((b - a) * t);
    }

    /// <summary>
    /// Clamps a floating-point value strictly between 0 and 1.
    /// </summary>
    /// <param name="value">The floating-point value to clamp.</param>
    /// <returns>The clamped value.</returns>
    public static float Clamp01(float value)
    {
        return Math.Clamp(value, 0f, 1f);
    }

    /// <summary>
    /// Ping-pongs a value back and forth between a minimum and maximum value.
    /// </summary>
    /// <param name="t">The input time or interpolant.</param>
    /// <param name="min">The minimum boundary of the ping-pong wave.</param>
    /// <param name="max">The maximum boundary of the ping-pong wave.</param>
    /// <param name="speed">The multiplier for the speed of the ping-pong effect.</param>
    /// <returns>A value oscillating continuously between <paramref name="min"/> and <paramref name="max"/>.</returns>
    public static float PingPong(float t, float min, float max, float speed = 1f)
    {
        return min + PingPong(t, max - min, speed);
    }

    /// <summary>
    /// Ping-pongs a value back and forth between 0 and a specified length.
    /// </summary>
    /// <param name="t">The input time or interpolant.</param>
    /// <param name="length">The maximum value to bounce against, starting from 0.</param>
    /// <param name="speed">The multiplier for the speed of the ping-pong effect.</param>
    /// <returns>A value oscillating continuously between 0 and <paramref name="length"/>.</returns>
    public static float PingPong(float t, float length, float speed = 1f)
    {
        var dx = speed * t;
        var floor = (int)MathF.Floor(dx);
        var phase = floor % 2; // 0 = forward, 1 = backward
        return Clamp01(((dx - floor) * ((2 * phase) - 1)) + 1 - phase) * length;
    }

    /// <summary>
    /// Loops a value strictly between 0 and a maximum length, behaving like a standard float modulo.
    /// </summary>
    /// <param name="t">The input value to loop.</param>
    /// <param name="length">The maximum length of the repeating sequence.</param>
    /// <returns>The wrapped value smoothly looping back to 0 upon reaching <paramref name="length"/>.</returns>
    public static float Repeat(float t, float length)
    {
        return Math.Clamp(t - (MathF.Floor(t / length) * length), 0f, length);
    }

    /// <summary>
    /// Rounds the provided value to the nearest integer value.
    /// </summary>
    /// <param name="value">The value to round.</param>
    /// <param name="rounding">The rounding behaviour when encountering values that are x.5f.</param>
    /// <returns>A rounded int.</returns>
    public static int RoundToInt(float value, MidpointRounding rounding = MidpointRounding.AwayFromZero)
    {
        return (int)MathF.Round(value, rounding);
    }

    /// <summary>
    /// Returns the smallest integer greater than or equal to the specified float.
    /// </summary>
    /// <param name="value">The float value to round up.</param>
    /// <returns>The rounded integer value.</returns>
    public static int CeilToInt(float value)
    {
        return (int)MathF.Ceiling(value);
    }

    /// <summary>
    /// Returns the largest integer smaller than or equal to the specified float.
    /// </summary>
    /// <param name="value">The float value to round down.</param>
    /// <returns>The rounded integer value.</returns>
    public static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }

    /// <summary>
    /// Interpolates between <paramref name="from"/> and <paramref name="to"/> with smoothing at the limits.
    /// </summary>
    /// <param name="from">The start value.</param>
    /// <param name="to">The end value.</param>
    /// <param name="t">The interpolation value, typically between 0 and 1.</param>
    /// <returns>The smoothed interpolated float.</returns>
    public static float SmoothStep(float from, float to, float t)
    {
        return from + (to - from) * (t * t * (3 - 2 * t));
    }

    /// <summary>
    /// Calculates the linear parameter t that produces the interpolant <paramref name="value"/> within the range [<paramref name="a"/>, <paramref name="b"/>].
    /// The result is clamped to the range [0, 1].
    /// </summary>
    /// <param name="a">The start of the range.</param>
    /// <param name="b">The end of the range.</param>
    /// <param name="value">The value to calculate the parameter for.</param>
    /// <returns>A percentage between 0 and 1 representing where the value falls within the range.</returns>
    public static float InverseLerp(float a, float b, float value)
    {
        return Clamp01((value - a) / (b - a));
    }

    /// <summary>
    /// Calculates the linear parameter t that produces the interpolant <paramref name="value"/> within the range [<paramref name="a"/>, <paramref name="b"/>].
    /// The result is not clamped and can be outside the range [0, 1].
    /// </summary>
    /// <param name="a">The start of the range.</param>
    /// <param name="b">The end of the range.</param>
    /// <param name="value">The value to calculate the parameter for.</param>
    /// <returns>The unclamped percentage representing where the value falls relative to the range.</returns>
    public static float InverseLerpUnclamped(float a, float b, float value)
    {
        return (value - a) / (b - a);
    }

    /// <summary>
    /// Finds the highest value among an arbitrary set of values.
    /// </summary>
    /// <param name="values">The set of values to find the highest value of.</param>
    /// <returns>The highest value.</returns>
    public static float Max(params float[] values)
    {
        var max = float.MinValue;

        foreach (var value in values)
        {
            if (value > max)
                max = value;
        }

        return max;
    }

    /// <summary>
    /// Finds the lowest value among an arbitrary set of values.
    /// </summary>
    /// <param name="values">The set of values to find the lowest value of.</param>
    /// <returns>The lowest value.</returns>
    public static float Min(params float[] values)
    {
        var min = float.MaxValue;

        foreach (var value in values)
        {
            if (value < min)
                min = value;
        }

        return min;
    }

    /// <summary>
    /// Checks to see if two double precision floating point numbers are nearly identical.
    /// </summary>
    /// <param name="a">The first value.</param>
    /// <param name="b">The second value.</param>
    /// <param name="epsilon">The smallest possible value.</param>
    /// <returns>true if both values are equal, or near each other within a certain level of tolerance.</returns>
    public static bool Approximately(double a, double b, double epsilon = double.Epsilon)
    {
        if (a == b)
            return true;

        return Math.Abs(b - a) < Math.Max(1E-15d * Math.Max(Math.Abs(a), Math.Abs(b)), epsilon * 8d);
    }

    /// <summary>
    /// Checks to see if two single precision floating point numbers are nearly identical.
    /// </summary>
    /// <inheritdoc cref="Approximately(double, double, double)"/>
    public static bool Approximately(float a, float b, float epsilon = float.Epsilon)
    {
        if (a == b)
            return true;

        return Math.Abs(b - a) < Math.Max(1E-06f * Math.Max(Math.Abs(a), Math.Abs(b)), epsilon * 8f);
    }
}
