using System.Drawing;
using IndigoEcho.Core;

namespace IndigoEcho.Level
{
    /// <summary>Контрольная точка (маяк), до которой возрождается игрок.</summary>
    public sealed class Checkpoint
    {
        public Rectangle Bounds { get; }
        public Vector2 RespawnPosition { get; }
        public bool Activated { get; internal set; }

        public Checkpoint(Vector2 respawnPosition, int tileSize)
        {
            RespawnPosition = respawnPosition;
            Bounds = new Rectangle(
                (int)respawnPosition.X - tileSize / 2,
                (int)respawnPosition.Y - 8,
                tileSize * 2,
                58 + 24);
        }
    }
}
