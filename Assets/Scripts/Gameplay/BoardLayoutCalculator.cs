using UnityEngine;

namespace NutCrown.Gameplay
{
    /// <summary>Arranges N bolts into centred rows that read well on a portrait screen.</summary>
    public static class BoardLayoutCalculator
    {
        public const float SpacingX = 1.42f;
        public const float SpacingZ = 1.75f;
        public const int MaxPerRow = 4;

        public static Vector3[] Compute(int count, out float boardWidth, out float boardDepth)
        {
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)MaxPerRow));
            if (count == 4) rows = 2;              // 2x2 looks better than 4 in a row
            int perRow = Mathf.CeilToInt(count / (float)rows);
            var positions = new Vector3[count];
            int index = 0;
            for (int r = 0; r < rows; r++)
            {
                int inRow = Mathf.Min(perRow, count - index);
                // Front rows sit closer to the camera (negative z).
                float z = ((rows - 1) * 0.5f - r) * SpacingZ * -1f;
                for (int c = 0; c < inRow; c++)
                {
                    float x = (c - (inRow - 1) * 0.5f) * SpacingX;
                    positions[index++] = new Vector3(x, 0f, -z);
                }
            }
            boardWidth = perRow * SpacingX + 0.5f;
            boardDepth = rows * SpacingZ + 0.3f;
            return positions;
        }
    }
}
