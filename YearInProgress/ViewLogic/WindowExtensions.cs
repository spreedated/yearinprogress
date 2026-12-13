using Avalonia;
using Avalonia.Controls;

namespace YearInProgress.ViewLogic
{
    public static class WindowExtensions
    {
        public static void CenterHorizontallyToOwner(this Window window)
        {
            if (window.Owner is not Window owner)
            {
                return;
            }

            PixelPoint ownerCenter = owner.PointToScreen(new Point(owner.ClientSize.Width / 2d, 0));
            PixelPoint windowCenter = window.PointToScreen(new Point(window.ClientSize.Width / 2d, 0));

            int offsetX = ownerCenter.X - windowCenter.X;

            window.Position = new PixelPoint(window.Position.X + offsetX, window.Position.Y);
        }
    }
}
