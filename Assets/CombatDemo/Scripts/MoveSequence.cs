// Reads the move list and tracks attacks actually started by the combat controller.
using System;
using UnityEngine;

internal sealed class MoveSequence
{
    [Serializable] private class Table { public Row[] 出招表; }
    [Serializable] private class Row { public string 招式, 输入, 效果; public bool 可破防; }

    private readonly Row[] rows;
    public string Display { get; }
    public string Keys { get; private set; } = "";
    public string Name { get; private set; }
    public bool BreaksArmor { get; private set; }
    public bool Interruptible { get; private set; }

    public MoveSequence(TextAsset asset)
    {
        rows = JsonUtility.FromJson<Table>(asset.text).出招表;
        Display = string.Join("\n", Array.ConvertAll(rows, row => row.招式 + "   " + row.输入
            + (string.IsNullOrEmpty(row.效果) ? "" : "\n  " + row.效果)));
        foreach (Row row in rows) row.输入 = row.输入.Replace(" ", "");
    }

    public void Clear() => Keys = "";

    public void Advance(bool heavy)
    {
        if (Keys.Length == 5) Clear();
        Keys += heavy ? "重" : "轻";
        Name = null;
        BreaksArmor = false;
        Interruptible = true;
        bool matched = false;
        foreach (Row row in rows)
        {
            string keys = row.输入.Replace("|", "");
            if (!keys.StartsWith(Keys, StringComparison.Ordinal)) continue;
            int count = 0;
            int pos = 0;
            while (count < Keys.Length)
                if (row.输入[pos++] != '|') count++;
            bool canInterrupt = pos < row.输入.Length && row.输入[pos] == '|';
            // For an ambiguous prefix either available route may still allow an interrupt.
            Interruptible = (matched && Interruptible) || canInterrupt;
            matched = true;
            if (Keys == keys)
            {
                Name = row.招式;
                BreaksArmor = row.可破防;
            }
        }
    }
}
