
using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.CvEnum;
using System;

namespace Algorithms.Sections
{
    public class MorphologicalOperations
    {
        #region Color dilation and erosion

        private static Image<Bgr, byte> ColorMorphology(
            Image<Bgr, byte> inputImage,
            int h, int w, bool dilation)
        {
            if (inputImage == null)
                throw new ArgumentNullException(nameof(inputImage));

            if (h <= 0 || w <= 0)
                throw new ArgumentException("Invalid mask dimensions!");

            if (h % 2 == 0)
                h++;

            if (w % 2 == 0)
                w++;

            int h_offset = h / 2;
            int w_offset = w / 2;

            Image<Bgr, byte> resultImage =
                new Image<Bgr, byte>(inputImage.Size);

            using (Image<Bgr, byte> borderImage =
                new Image<Bgr, byte>(
                    inputImage.Width + 2 * w_offset,
                    inputImage.Height + 2 * h_offset))
            {
                CvInvoke.CopyMakeBorder(
                    inputImage,
                    borderImage,
                    h_offset, h_offset,
                    w_offset, w_offset,
                    BorderType.Reflect101);

                for (int y = h_offset;
                    y < borderImage.Height - h_offset; y++)
                {
                    for (int x = w_offset;
                        x < borderImage.Width - w_offset; x++)
                    {
                        double bestNorm = dilation
                            ? double.MinValue
                            : double.MaxValue;

                        int bestY = y;
                        int bestX = x;

                        for (int i = -h_offset; i <= h_offset; i++)
                        {
                            for (int j = -w_offset; j <= w_offset; j++)
                            {
                                double b = borderImage.Data[y + i, x + j, 0];
                                double g = borderImage.Data[y + i, x + j, 1];
                                double r = borderImage.Data[y + i, x + j, 2];

                                double norm = Math.Sqrt(
                                    b * b + g * g + r * r);

                                if ((dilation && norm > bestNorm) ||
                                    (!dilation && norm < bestNorm))
                                {
                                    bestNorm = norm;
                                    bestY = y + i;
                                    bestX = x + j;
                                }
                            }
                        }

                        for (int c = 0; c < 3; c++)
                        {
                            resultImage.Data[
                                y - h_offset,
                                x - w_offset,
                                c] = borderImage.Data[bestY, bestX, c];
                        }
                    }
                }
            }

            return resultImage;
        }

        public static Image<Bgr, byte> ColorDilation(
            Image<Bgr, byte> inputImage, int h, int w)
        {
            return ColorMorphology(inputImage, h, w, true);
        }

        public static Image<Bgr, byte> ColorErosion(
            Image<Bgr, byte> inputImage, int h, int w)
        {
            return ColorMorphology(inputImage, h, w, false);
        }

        #endregion

        #region Color opening

        public static Image<Bgr, byte> ColorOpening(
            Image<Bgr, byte> inputImage, int h, int w)
        {
            using (Image<Bgr, byte> erodedImage =
                ColorErosion(inputImage, h, w))
            {
                return ColorDilation(erodedImage, h, w);
            }
        }

        #endregion

        #region Color closing

        public static Image<Bgr, byte> ColorClosing(
            Image<Bgr, byte> inputImage, int h, int w)
        {
            using (Image<Bgr, byte> dilatedImage =
                ColorDilation(inputImage, h, w))
            {
                return ColorErosion(dilatedImage, h, w);
            }
        }

        #endregion
    }
}
