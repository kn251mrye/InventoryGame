using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace InventoryGame.Helpers
{
    /// <summary>
    /// Плаваюча іконка предмета, яка рухається за курсором під час Drag-and-Drop.
    /// </summary>
    public sealed class DragIconAdorner : Adorner
    {
        private readonly Border _visual;
        private Point _position;

        public DragIconAdorner(UIElement adornedElement, ImageSource icon, Brush borderBrush)
            : base(adornedElement)
        {
            IsHitTestVisible = false;

            _visual = new Border
            {
                Width = 72,
                Height = 72,
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(Color.FromArgb(230, 38, 28, 22)),
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(2.2),
                Padding = new Thickness(6),
                Opacity = 0.92,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 12,
                    ShadowDepth = 4,
                    Opacity = 0.75
                },
                Child = new Image
                {
                    Source = icon,
                    Stretch = Stretch.Uniform
                }
            };

            AddVisualChild(_visual);
        }

        public void UpdatePosition(Point position)
        {
            _position = position;
            InvalidateArrange();
        }

        protected override int VisualChildrenCount => 1;

        protected override Visual GetVisualChild(int index) => _visual;

        protected override Size MeasureOverride(Size constraint)
        {
            _visual.Measure(constraint);
            return _visual.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            double x = _position.X - (_visual.Width / 2);
            double y = _position.Y - (_visual.Height / 2);
            _visual.Arrange(new Rect(x, y, _visual.Width, _visual.Height));
            return finalSize;
        }
    }
}
