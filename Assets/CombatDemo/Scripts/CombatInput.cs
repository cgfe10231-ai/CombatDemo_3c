// Samples controls and buffers action timestamps.
using UnityEngine;
using System.Collections.Generic;

internal sealed class CombatInput
{
    private readonly Queue<(bool heavy, float time, Vector3 cursor, int directionVersion)> presses = new Queue<(bool, float, Vector3, int)>();
    private float lastDodgePressTime = -99f;
    public bool SwitchMode => Input.GetKeyDown(KeyCode.F1);
    public bool ToggleRecordingView => Input.GetKeyDown(KeyCode.F2);
    public bool Reset => Input.GetKeyDown(KeyCode.R);

    public bool HasAttack(float window)
    {
        while (presses.Count > 0 && !HasBufferedInput(presses.Peek().time, window))
            presses.Dequeue();
        return presses.Count > 0;
    }

    public bool ConsumeHeavy(out Vector3 cursor, out int directionVersion)
    {
        var press = presses.Dequeue();
        cursor = press.cursor;
        directionVersion = press.directionVersion;
        return press.heavy;
    }
    public bool HasDodge(float window) => HasBufferedInput(lastDodgePressTime, window);
    public void ClearAttack() => presses.Clear();
    public void ClearDodge() => lastDodgePressTime = -99f;

    public void Sample(bool reserve = false)
    {
        float stamp = reserve ? float.PositiveInfinity : Time.unscaledTime;
        Record(Input.GetMouseButtonDown(0), Input.GetMouseButtonDown(1),
            Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift), Input.mousePosition, stamp);
    }

    internal void Record(bool light, bool heavy, bool dodge, Vector3 cursor, float stamp)
    {

        if (light != heavy) presses.Enqueue((heavy, stamp, cursor, DirectionVersion));
        if (dodge)
            lastDodgePressTime = stamp;
    }
    private int horizontalWinner, verticalWinner;
    private Vector3 previousMove;
    public int DirectionVersion { get; private set; }
    public bool TurnRequested { get; private set; }

    // Overlapping opposite keys use the newest press; releasing it restores the held key.
    private static float ReadAxis(string axis, KeyCode negative, KeyCode positive, ref int winner)
    {
        bool minus = Input.GetKeyDown(negative);
        bool plus = Input.GetKeyDown(positive);
        if (minus != plus) winner = plus ? 1 : -1;
        if (Input.GetKey(negative) && Input.GetKey(positive)) return winner;
        return Input.GetAxisRaw(axis);
    }

    public Vector3 ReadMoveInput()
    {
        float h = ReadAxis("Horizontal", KeyCode.A, KeyCode.D, ref horizontalWinner);
        float v = ReadAxis("Vertical", KeyCode.S, KeyCode.W, ref verticalWinner);
        Vector3 dir = new Vector3(h, 0f, v);
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        TurnRequested = dir.sqrMagnitude > .01f &&
            (previousMove.sqrMagnitude <= .01f || Vector3.Angle(previousMove, dir) > 1f);
        if (TurnRequested) DirectionVersion++;
        previousMove = dir;
        return dir;
    }
    private bool HasBufferedInput(float pressTime, float window)
    {
        if (float.IsPositiveInfinity(pressTime)) return true;
        if (window <= 0f)
        {
            // RAW 模式无缓冲，仅当帧有效
            return Mathf.Abs(Time.unscaledTime - pressTime) < 0.001f;
        }
        return (Time.unscaledTime - pressTime) <= window;
    }
}
