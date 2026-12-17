using UnityEngine;

namespace NutCrown.Gameplay
{
    /// <summary>Arranges N bolts into centred rows that read well on a portrait screen.</summary>
    public static class BoardLayoutCalculator
    {
        // Generous gaps so bolts and nuts read clearly on a phone (bolt base is ~1.24 wide).
        public const float SpacingX = 1.9f;
        public const float SpacingZ = 2.6f;   // deep enough that front nuts don't hide the row behind
        public const int MaxPerRow = 3;

        public static Vector3[] Compute(int count, out float boardWidth, out float boardDepth)
        {
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)MaxPerRow));
            if (count == 4) rows = 2;              // 2x2 looks better than a row of 3 + 1
            // Spread bolts evenly over the rows (e.g. 7 -> 3,2,2 instead of 3,3,1);
            // back rows take the extra bolt.
            int baseInRow = count / rows;
            int extra = count % rows;
            int widest = baseInRow + (extra > 0 ? 1 : 0);
            var positions = new Vector3[count];
            int index = 0;
            for (int r = 0; r < rows; r++)
            {
                int inRow = baseInRow + (r < extra ? 1 : 0);
                // Row 0 is the back row (positive z, away from the camera).
                float z = ((rows - 1) * 0.5f - r) * SpacingZ;
                for (int c = 0; c < inRow; c++)
                {
                    float x = (c - (inRow - 1) * 0.5f) * SpacingX;
                    positions[index++] = new Vector3(x, 0f, z);
                }
            }
            boardWidth = widest * SpacingX + 0.5f;
            boardDepth = rows * SpacingZ + 0.3f;
            return positions;
        }
    }
}
