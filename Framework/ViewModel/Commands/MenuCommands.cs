using Emgu.CV;
using Emgu.CV.Structure;

using System;
using System.Windows;
using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using System.Collections.Generic;
using PointCollection = System.Windows.Media.PointCollection;

using Framework.View;
using Framework.Model;
using Framework.Services;
using Framework.ViewModel.ColorLevels;
using static Framework.Utilities.DrawingHelper;
using static Framework.Utilities.FileHelper;

using Algorithms.Sections;
using Algorithms.Tools;
using Algorithms.Utilities;

namespace Framework.ViewModel.Commands
{
    public class MenuCommands : BaseVM
    {
        private readonly MainVM _mainVM;
        private readonly IImageStore _imageStore;
        private readonly IWindowService _windowService;

        public MenuCommands(MainVM mainVM, IImageStore imageStore, IWindowService windowService)
        {
            _mainVM = mainVM;
            _imageStore = imageStore;
            _windowService = windowService;
        }

        #region Properties
        private Image<Gray, byte> GrayInitialImage
        {
            get => _imageStore.GrayInitialImage;
            set => _imageStore.GrayInitialImage = value;
        }

        private Image<Gray, byte> GrayProcessedImage
        {
            get => _imageStore.GrayProcessedImage;
            set => _imageStore.GrayProcessedImage = value;
        }

        private Image<Bgr, byte> ColorInitialImage
        {
            get => _imageStore.ColorInitialImage;
            set => _imageStore.ColorInitialImage = value;
        }

        private Image<Bgr, byte> ColorProcessedImage
        {
            get => _imageStore.ColorProcessedImage;
            set => _imageStore.ColorProcessedImage = value;
        }

        private PointCollection MouseClickCollection
        {
            get => _imageStore.MouseClickCollection;
        }

        private Point LastMouseClick
        {
            get => _imageStore.LastMouseClick;
        }

        private double ScaleValue
        {
            get => _mainVM.ScaleValue;
            set => _mainVM.ScaleValue = value;
        }
        #endregion

        #region File

        #region Load grayscale image
        private RelayCommand _loadGrayscaleImageCommand;
        public RelayCommand LoadGrayscaleImageCommand
        {
            get
            {
                if (_loadGrayscaleImageCommand == null)
                    _loadGrayscaleImageCommand = new RelayCommand(LoadGrayscaleImage);
                return _loadGrayscaleImageCommand;
            }
        }

        private void LoadGrayscaleImage(object parameter)
        {
            var image = AskForImage<Gray>("Select a grayscale picture");
            if (image != null)
            {
                Clear(parameter);
                GrayInitialImage = image;
            }
        }
        #endregion

        #region Load color image
        private ICommand _loadColorImageCommand;
        public ICommand LoadColorImageCommand
        {
            get
            {
                if (_loadColorImageCommand == null)
                    _loadColorImageCommand = new RelayCommand(LoadColorImage);
                return _loadColorImageCommand;
            }
        }

        private void LoadColorImage(object parameter)
        {
            var image = AskForImage<Bgr>("Select a color picture");
            if (image != null)
            {
                Clear(parameter);
                ColorInitialImage = image;
            }
        }
        #endregion

        #region Save processed image
        private ICommand _saveProcessedImageCommand;
        public ICommand SaveProcessedImageCommand
        {
            get
            {
                if (_saveProcessedImageCommand == null)
                    _saveProcessedImageCommand = new RelayCommand(SaveProcessedImage);
                return _saveProcessedImageCommand;
            }
        }

        private void SaveProcessedImage(object parameter)
        {
            if (GrayProcessedImage == null && ColorProcessedImage == null)
            {
                MessageBox.Show("If you want to save your processed image, " +
                    "please load and process an image first!");
                return;
            }

            string imagePath = SaveFileDialog("image.jpg");
            if (imagePath != null)
            {
                if (GrayProcessedImage != null)
                    SaveImage(GrayProcessedImage, imagePath);
                else
                    SaveImage(ColorProcessedImage, imagePath);
                Process.Start(imagePath);
            }
        }
        #endregion

        #region Exit
        private ICommand _exitCommand;
        public ICommand ExitCommand
        {
            get
            {
                if (_exitCommand == null)
                    _exitCommand = new RelayCommand(Exit);
                return _exitCommand;
            }
        }

        private void Exit(object parameter)
        {
            Application.Current.Shutdown();
        }
        #endregion

        #endregion

        #region Edit

        #region Remove drawn shapes
        private ICommand _removeDrawnShapesCommand;
        public ICommand RemoveDrawnShapesCommand
        {
            get
            {
                if (_removeDrawnShapesCommand == null)
                    _removeDrawnShapesCommand = new RelayCommand(RemoveDrawnShapes);
                return _removeDrawnShapesCommand;
            }
        }

        private void RemoveDrawnShapes(object parameter)
        {
            foreach (var canvas in parameter as object[] ?? new[] { parameter })
                RemoveUiElements(canvas as Canvas);
        }
        #endregion

        #region Clear initial canvas
        private ICommand _clearInitialCanvasCommand;
        public ICommand ClearInitialCanvasCommand
        {
            get
            {
                if (_clearInitialCanvasCommand == null)
                    _clearInitialCanvasCommand = new RelayCommand(ClearInitialCanvas);
                return _clearInitialCanvasCommand;
            }
        }

        private void ClearInitialCanvas(object parameter)
        {
            RemoveUiElements(parameter as Canvas);

            _imageStore.ClearInitial();
        }
        #endregion

        #region Clear processed canvas
        private ICommand _clearProcessedCanvasCommand;
        public ICommand ClearProcessedCanvasCommand
        {
            get
            {
                if (_clearProcessedCanvasCommand == null)
                    _clearProcessedCanvasCommand = new RelayCommand(ClearProcessedCanvas);
                return _clearProcessedCanvasCommand;
            }
        }

        private void ClearProcessedCanvas(object parameter)
        {
            RemoveUiElements(parameter as Canvas);

            _imageStore.ClearProcessed();
        }
        #endregion

        #region Closing all open windows and clear both canvases
        private ICommand _clearCommand;
        public ICommand ClearCommand
        {
            get
            {
                if (_clearCommand == null)
                    _clearCommand = new RelayCommand(Clear);
                return _clearCommand;
            }
        }

        private void Clear(object parameter)
        {
            _windowService.CloseAllChildWindows();

            ScaleValue = 1;

            var canvases = (object[])parameter;
            ClearInitialCanvas(canvases[0]);
            ClearProcessedCanvas(canvases[1]);
        }
        #endregion

        #endregion

        #region Tools

        #region Magnifier
        private ICommand _magnifierCommand;
        public ICommand MagnifierCommand
        {
            get
            {
                if (_magnifierCommand == null)
                    _magnifierCommand = new RelayCommand(Magnifier);
                return _magnifierCommand;
            }
        }

        private void Magnifier(object parameter)
        {
            if (_windowService.IsMagnifierOpen || IsAreaSelected())
                _windowService.ShowMagnifier();
        }

        #region Mirror image

        private ICommand _mirrorImageCommand;

        public ICommand MirrorImageCommand
        {
            get
            {
                if (_mirrorImageCommand == null)
                    _mirrorImageCommand = new RelayCommand(MirrorImage);

                return _mirrorImageCommand;
            }
        }

        private void MirrorImage(object parameter)
        {
            if (!IsImageLoaded())
                return;

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
                GrayProcessedImage = Tools.Mirror(GrayInitialImage);
            else if (ColorInitialImage != null)
                ColorProcessedImage = Tools.Mirror(ColorInitialImage);
        }

        #endregion

        #region Rotate clockwise

        private ICommand _rotateClockwiseCommand;

        public ICommand RotateClockwiseCommand
        {
            get
            {
                if (_rotateClockwiseCommand == null)
                    _rotateClockwiseCommand = new RelayCommand(RotateClockwise);

                return _rotateClockwiseCommand;
            }
        }

        private void RotateClockwise(object parameter)
        {
            if (!IsImageLoaded())
                return;

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
                GrayProcessedImage = Tools.RotateClockwise(GrayInitialImage);
            else if (ColorInitialImage != null)
                ColorProcessedImage = Tools.RotateClockwise(ColorInitialImage);
        }

        #endregion

        #region Rotate anti-clockwise

        private ICommand _rotateAntiClockwiseCommand;

        public ICommand RotateAntiClockwiseCommand
        {
            get
            {
                if (_rotateAntiClockwiseCommand == null)
                    _rotateAntiClockwiseCommand = new RelayCommand(RotateAntiClockwise);

                return _rotateAntiClockwiseCommand;
            }
        }

        private void RotateAntiClockwise(object parameter)
        {
            if (!IsImageLoaded())
                return;

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
                GrayProcessedImage = Tools.RotateAntiClockwise(GrayInitialImage);
            else if (ColorInitialImage != null)
                ColorProcessedImage = Tools.RotateAntiClockwise(ColorInitialImage);
        }

        #endregion

        #region Crop image

        private ICommand _cropImageCommand;

        public ICommand CropImageCommand
        {
            get
            {
                if (_cropImageCommand == null)
                    _cropImageCommand = new RelayCommand(CropImage);

                return _cropImageCommand;
            }
        }

        private void CropImage(object parameter)
        {
            if (!IsImageLoaded())
                return;

            if (MouseClickCollection.Count < 2)
            {
                MessageBox.Show("Please select two corners of the crop area!");
                return;
            }

            Point p1 = MouseClickCollection[MouseClickCollection.Count - 2];
            Point p2 = MouseClickCollection[MouseClickCollection.Count - 1];

            int x1 = (int)Math.Min(p1.X, p2.X);
            int y1 = (int)Math.Min(p1.Y, p2.Y);

            int x2 = (int)Math.Max(p1.X, p2.X);
            int y2 = (int)Math.Max(p1.Y, p2.Y);

            int imageWidth = GrayInitialImage != null
                ? GrayInitialImage.Width : ColorInitialImage.Width;

            int imageHeight = GrayInitialImage != null
                ? GrayInitialImage.Height : ColorInitialImage.Height;

            x1 = Math.Max(0, Math.Min(x1, imageWidth));
            x2 = Math.Max(0, Math.Min(x2, imageWidth));
            y1 = Math.Max(0, Math.Min(y1, imageHeight));
            y2 = Math.Max(0, Math.Min(y2, imageHeight));

            if (x2 <= x1 || y2 <= y1)
            {
                MessageBox.Show("Invalid crop area!");
                return;
            }

            ClearProcessedCanvas(parameter);

            double[] means;
            double[] stdDevs;

            if (GrayInitialImage != null)
            {
                GrayProcessedImage =
                    Tools.Crop(GrayInitialImage, x1, y1, x2, y2);

                Tools.CalculateStatistics(
                    GrayProcessedImage, out means, out stdDevs);

                _mainVM.CropStatistics =
                    $"Mean: {means[0]:F2} | StdDev: {stdDevs[0]:F2}";
            }
            else
            {
                ColorProcessedImage =
                    Tools.Crop(ColorInitialImage, x1, y1, x2, y2);

                Tools.CalculateStatistics(
                    ColorProcessedImage, out means, out stdDevs);

                _mainVM.CropStatistics =
                    $"B: {means[0]:F2} / {stdDevs[0]:F2}\n" +
                    $"G: {means[1]:F2} / {stdDevs[1]:F2}\n" +
                    $"R: {means[2]:F2} / {stdDevs[2]:F2}";
            }
        }

        #endregion

        #endregion

        #region Visualize color levels

        #region Row color levels
        private ICommand _rowColorLevelsCommand;
        public ICommand RowColorLevelsCommand
        {
            get
            {
                if (_rowColorLevelsCommand == null)
                    _rowColorLevelsCommand = new RelayCommand(RowColorLevels);
                return _rowColorLevelsCommand;
            }
        }

        private void RowColorLevels(object parameter)
        {
            if (_windowService.IsRowColorLevelsOpen || IsAreaSelected())
                _windowService.ShowColorLevels(ColorLevelsType.Row);
        }
        #endregion

        #region Column color levels
        private ICommand _columnColorLevelsCommand;
        public ICommand ColumnColorLevelsCommand
        {
            get
            {
                if (_columnColorLevelsCommand == null)
                    _columnColorLevelsCommand = new RelayCommand(ColumnColorLevels);
                return _columnColorLevelsCommand;
            }
        }

        private void ColumnColorLevels(object parameter)
        {
            if (_windowService.IsColumnColorLevelsOpen || IsAreaSelected())
                _windowService.ShowColorLevels(ColorLevelsType.Column);
        }
        #endregion

        #endregion

        #region Visualize image histogram

        #region Initial image histogram
        private ICommand _histogramInitialImageCommand;
        public ICommand HistogramInitialImageCommand
        {
            get
            {
                if (_histogramInitialImageCommand == null)
                    _histogramInitialImageCommand = new RelayCommand(HistogramInitialImage);
                return _histogramInitialImageCommand;
            }
        }

        private void HistogramInitialImage(object parameter)
        {
            if (!IsImageLoaded())
                return;

            _windowService.ShowHistogram(ImageCanvasType.Initial);
        }
        #endregion

        #region Processed image histogram
        private ICommand _histogramProcessedImageCommand;
        public ICommand HistogramProcessedImageCommand
        {
            get
            {
                if (_histogramProcessedImageCommand == null)
                    _histogramProcessedImageCommand = new RelayCommand(HistogramProcessedImage);
                return _histogramProcessedImageCommand;
            }
        }

        private void HistogramProcessedImage(object parameter)
        {
            if (!IsImageProcessed())
                return;

            _windowService.ShowHistogram(ImageCanvasType.Processed);
        }
        #endregion

        #region Initial normalized histogram

        private ICommand _normalizedInitialHistogramCommand;

        public ICommand NormalizedInitialHistogramCommand
        {
            get
            {
                if (_normalizedInitialHistogramCommand == null)
                    _normalizedInitialHistogramCommand =
                        new RelayCommand(NormalizedInitialHistogram);

                return _normalizedInitialHistogramCommand;
            }
        }

        private void NormalizedInitialHistogram(object parameter)
        {
            if (!IsImageLoaded())
                return;

            _windowService.ShowHistogram(ImageCanvasType.Initial, true);
        }

        #endregion

        #region Processed normalized histogram

        private ICommand _normalizedProcessedHistogramCommand;

        public ICommand NormalizedProcessedHistogramCommand
        {
            get
            {
                if (_normalizedProcessedHistogramCommand == null)
                    _normalizedProcessedHistogramCommand =
                        new RelayCommand(NormalizedProcessedHistogram);

                return _normalizedProcessedHistogramCommand;
            }
        }

        private void NormalizedProcessedHistogram(object parameter)
        {
            if (!IsImageProcessed())
                return;

            _windowService.ShowHistogram(ImageCanvasType.Processed, true);
        }

        #endregion

        #endregion

        #region Copy image
        private ICommand _copyImageCommand;
        public ICommand CopyImageCommand
        {
            get
            {
                if (_copyImageCommand == null)
                    _copyImageCommand = new RelayCommand(CopyImage);
                return _copyImageCommand;
            }
        }

        private void CopyImage(object parameter)
        {
            if (!IsImageLoaded())
                return;

            ClearProcessedCanvas(parameter);

            if (ColorInitialImage != null)
            {
                ColorProcessedImage = Tools.Copy(ColorInitialImage);
            }
            else if (GrayInitialImage != null)
            {
                GrayProcessedImage = Tools.Copy(GrayInitialImage);
            }
        }
        #endregion

        #region Invert image
        private ICommand _invertImageCommand;
        public ICommand InvertImageCommand
        {
            get
            {
                if (_invertImageCommand == null)
                    _invertImageCommand = new RelayCommand(InvertImage);
                return _invertImageCommand;
            }
        }

        private void InvertImage(object parameter)
        {
            if (!IsImageLoaded())
                return;

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
            {
                GrayProcessedImage = Tools.Invert(GrayInitialImage);
            }
            else if (ColorInitialImage != null)
            {
                ColorProcessedImage = Tools.Invert(ColorInitialImage);
            }
        }
        #endregion

        #region Convert color image to grayscale image
        private ICommand _convertImageToGrayscaleCommand;
        public ICommand ConvertImageToGrayscaleCommand
        {
            get
            {
                if (_convertImageToGrayscaleCommand == null)
                    _convertImageToGrayscaleCommand = new RelayCommand(ConvertImageToGrayscale);
                return _convertImageToGrayscaleCommand;
            }
        }

        private void ConvertImageToGrayscale(object parameter)
        {
            if (!IsImageLoaded())
                return;

            if (GrayInitialImage != null)
            {
                MessageBox.Show("It is possible to convert only color images!");
                return;
            }

            ClearProcessedCanvas(parameter);

            GrayProcessedImage = Tools.Convert(ColorInitialImage);
        }
        #endregion

        #region Binary image
        private ICommand _binaryImageCommand;
        public ICommand BinaryImageCommand
        {
            get
            {
                if (_binaryImageCommand == null)
                    _binaryImageCommand = new RelayCommand(BinaryImage);
                return _binaryImageCommand;
            }
        }

        private void BinaryImage(object parameter)
        {
            if (!IsImageLoaded())
                return;

            List<string> labels = new List<string>{"Threshold", };
            DialogWindow window = new DialogWindow(_mainVM, labels);
            window.ShowDialog();

            List<double> values = window.GetValues();
            if (values == null)
                return;

            byte threshold = (byte)values[0];


            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
            {
                GrayProcessedImage = Tools.Binary(GrayInitialImage, threshold);
            }
            else if (ColorInitialImage != null)
            {
                var grayImage = Tools.Convert(ColorInitialImage);
                GrayProcessedImage = Tools.Binary(grayImage, threshold);
            }
        }
        #endregion

        #endregion

        #region Pointwise operations

        #region Contrast and Brightness

        private ICommand _contrastBrightnessCommand;

        public ICommand ContrastBrightnessCommand
        {
            get
            {
                if (_contrastBrightnessCommand == null)
                    _contrastBrightnessCommand =
                        new RelayCommand(ContrastBrightness);

                return _contrastBrightnessCommand;
            }
        }

        private void ContrastBrightness(object parameter)
        {
            if (!IsImageLoaded())
                return;

            List<string> labels = new List<string> { "Alpha", "Beta" };

            DialogWindow window = new DialogWindow(_mainVM, labels);
            window.ShowDialog();

            List<double> values = window.GetValues();

            if (values == null || values.Count < 2)
                return;

            double alpha = values[0];
            double beta = values[1];

            if (double.IsNaN(alpha) || double.IsInfinity(alpha) ||
                alpha <= 0 || double.IsNaN(beta) || double.IsInfinity(beta))
            {
                MessageBox.Show("Alpha must be positive and both values must be finite!");
                return;
            }

            byte[] LUT = PointwiseOperations.ContrastAndBrightness(alpha, beta);

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
                GrayProcessedImage = PointwiseOperations.ApplyLUT(GrayInitialImage, LUT);
            else if (ColorInitialImage != null)
                ColorProcessedImage = PointwiseOperations.ApplyLUT(ColorInitialImage, LUT);
        }

        #endregion

        #region Gamma operator

        private ICommand _gammaCommand;

        public ICommand GammaCommand
        {
            get
            {
                if (_gammaCommand == null)
                    _gammaCommand = new RelayCommand(GammaOperator);

                return _gammaCommand;
            }
        }

        private void GammaOperator(object parameter)
        {
            if (!IsImageLoaded())
                return;

            List<string> labels = new List<string> { "Gamma" };

            DialogWindow window = new DialogWindow(_mainVM, labels);
            window.ShowDialog();

            List<double> values = window.GetValues();

            if (values == null || values.Count < 1)
                return;

            double gamma = values[0];

            if (gamma <= 0 || double.IsNaN(gamma) || double.IsInfinity(gamma))
            {
                MessageBox.Show("Gamma must be strictly positive!");
                return;
            }

            byte[] LUT = PointwiseOperations.Gamma(gamma);

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
                GrayProcessedImage = PointwiseOperations.ApplyLUT(GrayInitialImage, LUT);
            else if (ColorInitialImage != null)
                ColorProcessedImage = PointwiseOperations.ApplyLUT(ColorInitialImage, LUT);
        }

        #endregion

        #endregion


        #region Thresholding

        private ICommand _otsuThresholdCommand;

        public ICommand OtsuThresholdCommand
        {
            get
            {
                if (_otsuThresholdCommand == null)
                    _otsuThresholdCommand = new RelayCommand(OtsuThreshold);

                return _otsuThresholdCommand;
            }
        }

        private void OtsuThreshold(object parameter)
        {
            if (!IsImageLoaded())
                return;

            Image<Gray, byte> grayImage;

            if (GrayInitialImage != null)
            {
                grayImage = GrayInitialImage;
            }
            else if (ColorInitialImage != null)
            {
                grayImage = Tools.Convert(ColorInitialImage);
            }
            else
            {
                return;
            }

            byte threshold = Thresholding.OtsuThreshold(grayImage);

            ClearProcessedCanvas(parameter);
            GrayProcessedImage = Tools.Binary(grayImage, threshold);

            MessageBox.Show(
                "Pragul Otsu calculat este T = " + threshold,
                "Otsu Threshold",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        #endregion

        #region Filters

        #region Separable filter
        private ICommand _SeparableFilterCommand;
        public ICommand SeparableFilterCommand
        {
            get
            {
                if (_SeparableFilterCommand == null)
                    _SeparableFilterCommand = new RelayCommand(SeparableFilter);
                return _SeparableFilterCommand;
            }
        }

        private void SeparableFilter(object parameter)
        {
            if (!IsImageLoaded())
                return;

            double[] v = { 0.25, 0.5, 0.25 };

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
            {
                GrayProcessedImage = Filters.SeparableFilter(GrayInitialImage, v);
            }
            else if (ColorInitialImage != null)
            {
                ColorProcessedImage = Filters.SeparableFilter(ColorInitialImage, v);
            }
        }
        #endregion

        #region Smoothing filter

        private ICommand _SmoothingFilterCommand;

        public ICommand SmoothingFilterCommand
        {
            get
            {
                if (_SmoothingFilterCommand == null)
                    _SmoothingFilterCommand = new RelayCommand(SmoothingFilter);

                return _SmoothingFilterCommand;
            }
        }

        private void SmoothingFilter(object parameter)
        {
            double[,] mask =
            {
                { 0.1, 0.1, 0.1 },
                { 0.1, 0.2, 0.1 },
                { 0.1, 0.1, 0.1 }
            };

            ApplyCustomFilter(parameter, mask);
        }

        private void ApplyCustomFilter(object parameter, double[,] mask)
        {
            if (!IsImageLoaded())
                return;

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
            {
                GrayProcessedImage =
                    Filters.ApplyFilter(GrayInitialImage, mask);
            }
            else if (ColorInitialImage != null)
            {
                ColorProcessedImage =
                    Filters.ApplyFilter(ColorInitialImage, mask);
            }
        }

        #endregion

        #region Sharpening filter

        private ICommand _SharpeningFilterCommand;

        public ICommand SharpeningFilterCommand
        {
            get
            {
                if (_SharpeningFilterCommand == null)
                    _SharpeningFilterCommand = new RelayCommand(SharpeningFilter);

                return _SharpeningFilterCommand;
            }
        }

        private void SharpeningFilter(object parameter)
        {
            double[,] mask =
            {
        {  0, -1,  0 },
        { -1,  5, -1 },
        {  0, -1,  0 }
    };

            ApplyCustomFilter(parameter, mask);
        }

        #endregion

        #region Gauss filter
        private ICommand _GaussFilterCommand;
        public ICommand GaussFilterCommand
        {
            get
            {
                if (_GaussFilterCommand == null)
                    _GaussFilterCommand = new RelayCommand(GaussFilter);
                return _GaussFilterCommand;
            }
        }

        private void GaussFilter(object parameter)
        {
            if (!IsImageLoaded())
                return;

            List<string> labels = new List<string> { "SigmaX", "SigmaY" };
            DialogWindow window = new DialogWindow(_mainVM, labels);
            window.ShowDialog();

            List<double> values = window.GetValues();
            if (values == null)
                return;

            double sigmaX = values[0];
            double sigmaY = values[1];


            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
            {
                GrayProcessedImage = Filters.GaussFilter(GrayInitialImage, sigmaX, sigmaY);
            }
            else if (ColorInitialImage != null)
            {
                ColorProcessedImage = Filters.GaussFilter(ColorInitialImage, sigmaX, sigmaY);
            }
        }
        #endregion

        #region Median filter

        private ICommand _MedianFilterCommand;

        public ICommand MedianFilterCommand
        {
            get
            {
                if (_MedianFilterCommand == null)
                    _MedianFilterCommand = new RelayCommand(MedianFilter);

                return _MedianFilterCommand;
            }
        }

        private void MedianFilter(object parameter)
        {
            if (!IsImageLoaded())
                return;

            List<string> labels = new List<string> { "Kernel size" };

            DialogWindow window = new DialogWindow(_mainVM, labels);
            window.ShowDialog();

            List<double> values = window.GetValues();

            double value = values[0];

            int kernelSize = (int)value;

            ClearProcessedCanvas(parameter);

            GrayProcessedImage = Filters.MedianFiltering(GrayInitialImage, kernelSize);
        }

        #endregion


        #region Prewitt color gradient

        private ICommand _prewittColorCommand;

        public ICommand PrewittColorCommand
        {
            get
            {
                if (_prewittColorCommand == null)
                    _prewittColorCommand =
                        new RelayCommand(PrewittColor);

                return _prewittColorCommand;
            }
        }

        private void PrewittColor(object parameter)
        {
            if (!IsImageLoaded())
                return;

            if (ColorInitialImage == null)
            {
                MessageBox.Show(
                    "Please load a color image!",
                    "Prewitt color gradient",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            
            List<string> labels = new List<string>
            {
                "Threshold (T)"
            };

            DialogWindow window = new DialogWindow(_mainVM, labels);
            window.ShowDialog();

            List<double> values = window.GetValues();

            if (values == null || values.Count < 1)
                return;

            double threshold = values[0];

            if (threshold < 0 ||
                double.IsNaN(threshold) ||
                double.IsInfinity(threshold))
            {
                MessageBox.Show(
                    "Threshold must be a non-negative number!");

                return;
            }

            ClearProcessedCanvas(parameter);

            ColorProcessedImage =
                Filters.PrewittColor(ColorInitialImage, threshold);
        }

        #endregion


        #endregion


        #region Morphological operations

        private ICommand _colorOpeningCommand;

        public ICommand ColorOpeningCommand
        {
            get
            {
                if (_colorOpeningCommand == null)
                    _colorOpeningCommand =
                        new RelayCommand(ColorOpening);

                return _colorOpeningCommand;
            }
        }

        private ICommand _colorClosingCommand;

        public ICommand ColorClosingCommand
        {
            get
            {
                if (_colorClosingCommand == null)
                    _colorClosingCommand =
                        new RelayCommand(ColorClosing);

                return _colorClosingCommand;
            }
        }

        private void ColorOpening(object parameter)
        {
            ApplyColorMorphology(parameter, true);
        }

        private void ColorClosing(object parameter)
        {
            ApplyColorMorphology(parameter, false);
        }

        private void ApplyColorMorphology(object parameter, bool opening)
        {
            if (!IsImageLoaded())
                return;

            if (ColorInitialImage == null)
            {
                MessageBox.Show("Please load a color image!");
                return;
            }

            List<string> labels = new List<string>
    {
        "Height (h)",
        "Width (w)"
    };

            DialogWindow window = new DialogWindow(_mainVM, labels);
            window.ShowDialog();

            List<double> values = window.GetValues();

            if (values == null || values.Count < 2)
                return;

            double height = values[0];
            double width = values[1];

            if (double.IsNaN(height) || double.IsInfinity(height) ||
                double.IsNaN(width) || double.IsInfinity(width) ||
                height <= 0 || width <= 0 ||
                height > int.MaxValue || width > int.MaxValue ||
                height != Math.Truncate(height) ||
                width != Math.Truncate(width))
            {
                MessageBox.Show("Height and width must be positive integers!");
                return;
            }

            int h = (int)height;
            int w = (int)width;

            ClearProcessedCanvas(parameter);

            if (opening)
            {
                ColorProcessedImage =
                    MorphologicalOperations.ColorOpening(
                        ColorInitialImage, h, w);
            }
            else
            {
                ColorProcessedImage =
                    MorphologicalOperations.ColorClosing(
                        ColorInitialImage, h, w);
            }
        }

        #endregion


        #region Geometric transformations

        #endregion

        #region Segmentation
        #endregion

        #region Use processed image as initial image
        private ICommand _useProcessedImageAsInitialImageCommand;
        public ICommand UseProcessedImageAsInitialImageCommand
        {
            get
            {
                if (_useProcessedImageAsInitialImageCommand == null)
                    _useProcessedImageAsInitialImageCommand = new RelayCommand(UseProcessedImageAsInitialImage);
                return _useProcessedImageAsInitialImageCommand;
            }
        }

        private void UseProcessedImageAsInitialImage(object parameter)
        {
            if (!IsImageProcessed())
                return;

            var canvases = (object[])parameter;

            ClearInitialCanvas(canvases[0]);

            if (GrayProcessedImage != null)
            {
                GrayInitialImage = GrayProcessedImage;
            }
            else if (ColorProcessedImage != null)
            {
                ColorInitialImage = ColorProcessedImage;
            }

            ClearProcessedCanvas(canvases[1]);
        }
        #endregion

        #region Helpers
        private Image<TColor, byte> AskForImage<TColor>(string dialogTitle)
            where TColor : struct, IColor
        {
            _windowService.CloseAllChildWindows();

            string fileName = LoadFileDialog(dialogTitle);
            return fileName != null ? ReadImage<TColor>(fileName) : null;
        }

        private static Image<TColor, byte> ReadImage<TColor>(string fileName)
            where TColor : struct, IColor
        {
            try
            {
                return LoadImage<TColor>(fileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"The image could not be opened:\n{fileName}\n\n{ex.Message}");
                return null;
            }
        }

        private bool IsImageLoaded()
        {
            if (GrayInitialImage != null || ColorInitialImage != null)
                return true;

            MessageBox.Show("Please add an image!");
            return false;
        }

        private bool IsImageProcessed()
        {
            if (GrayProcessedImage != null || ColorProcessedImage != null)
                return true;

            MessageBox.Show("Please process an image first!");
            return false;
        }

        private bool IsAreaSelected()
        {
            if (!IsImageLoaded())
                return false;

            if (MouseClickCollection.Count > 0)
                return true;

            MessageBox.Show("Please select an area first!");
            return false;
        }
        #endregion
    }
}