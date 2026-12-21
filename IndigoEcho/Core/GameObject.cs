using System.Drawing;
using IndigoEcho.Core;

namespace IndigoEcho
{
    /// <summary>
    /// Абстрактный базовый класс для всех игровых объектов.
    /// Реализует принципы абстракции, инкапсуляции и полиморфизма.
    /// </summary>
    public abstract class GameObject
    {
        private Vector2 _position;
        private bool    _isActive;

        public Vector2 Position
        {
            get => _position;
            set => _position = value;
        }

        public bool IsActive
        {
            get => _isActive;
            set => _isActive = value;
        }

        public int Width  { get; protected set; }
        public int Height { get; protected set; }

        public Rectangle BoundingBox =>
            new Rectangle((int)_position.X, (int)_position.Y, Width, Height);

        protected GameObject(Vector2 position, int width, int height)
        {
            _position = position;
            Width     = width;
            Height    = height;
            _isActive = true;
        }

        public abstract void Update(float deltaTime);
        public abstract void Draw(Graphics g, Vector2 cameraOffset);
        public abstract void OnCollision(GameObject other);

        public bool CheckCollision(GameObject other)
        {
            if (!IsActive || !other.IsActive) return false;
            return BoundingBox.IntersectsWith(other.BoundingBox);
        }
    }
}