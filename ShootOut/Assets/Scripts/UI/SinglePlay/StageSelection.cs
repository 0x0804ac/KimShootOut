using System;
using UnityEngine;

[Serializable]
internal sealed class StageSelection
{
    private int count;
    private int index;

    private event Action changed;

    internal void RegiesterChangedAction(Action changedFunc)
    {
        changed += changedFunc;
    }

    internal void UnregisterChangedAction(Action changedFunc)
    {
        changed -= changedFunc;
    }

    internal bool HasPrevious()
    {
        return index > 0;
    }

    internal int GetCount()
    {
        return count;
    }

    internal int GetIndex()
    {
        return index;
    }

    internal bool HasNext()
    {
        return index < count - 1;
    }

    internal StageSelection(int count, int initialIndex)
    {
        Reset(count, initialIndex);
    }

    internal void Reset(int count, int initialIndex)
    {
        this.count = Math.Max(0, count);
        index = this.count == 0 ? -1 : Math.Clamp(initialIndex, 0, this.count - 1);
    }

    internal void Move(int direction)
    {
        bool canMove = (direction == -1 && HasPrevious()) || (direction == 1 && HasNext());
        if (!canMove)
        {
            return;
        }
        index += direction;
        changed?.Invoke();
    }
}
