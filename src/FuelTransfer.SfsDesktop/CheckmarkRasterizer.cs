using System;

namespace FuelTransfer.SfsDesktop
{
    internal static class CheckmarkRasterizer
    {
        internal const int Width = 96;
        internal const int Height = 48;
        private const int SamplesPerAxis = 4;
        private const double Radius = 7.0;

        internal static byte[] CreateAlphaMask()
        {
            byte[] alpha = new byte[Width * Height];
            double radiusSquared = Radius * Radius;
            int sampleCount = SamplesPerAxis * SamplesPerAxis;

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int covered = 0;
                    for (int sampleY = 0;
                        sampleY < SamplesPerAxis;
                        sampleY++)
                    {
                        for (int sampleX = 0;
                            sampleX < SamplesPerAxis;
                            sampleX++)
                        {
                            double pointX = x +
                                (sampleX + 0.5) / SamplesPerAxis;
                            double pointY = y +
                                (sampleY + 0.5) / SamplesPerAxis;
                            double first = DistanceSquaredToSegment(
                                pointX, pointY,
                                8.0, 26.0,
                                36.0, 10.0);
                            double second = DistanceSquaredToSegment(
                                pointX, pointY,
                                36.0, 10.0,
                                88.0, 38.0);
                            if (Math.Min(first, second) <= radiusSquared)
                            {
                                covered++;
                            }
                        }
                    }

                    alpha[y * Width + x] = (byte)(
                        (covered * 255 + sampleCount / 2) / sampleCount);
                }
            }

            return alpha;
        }

        private static double DistanceSquaredToSegment(
            double x,
            double y,
            double startX,
            double startY,
            double endX,
            double endY)
        {
            double deltaX = endX - startX;
            double deltaY = endY - startY;
            double lengthSquared = deltaX * deltaX + deltaY * deltaY;
            double t = ((x - startX) * deltaX +
                        (y - startY) * deltaY) /
                       lengthSquared;
            t = Math.Max(0.0, Math.Min(1.0, t));
            double nearestX = startX + t * deltaX;
            double nearestY = startY + t * deltaY;
            double distanceX = x - nearestX;
            double distanceY = y - nearestY;
            return distanceX * distanceX + distanceY * distanceY;
        }
    }
}
