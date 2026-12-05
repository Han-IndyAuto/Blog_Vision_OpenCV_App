using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace Vision_OpenCV_App
{
    public class OpenCVService
    {

        public Mat _srcImage;         // Original Image
        public Mat _destImage;        // Processing Image

        // 화면 버퍼 : WPF의 이미지 객체
        public ImageSource _cachedOriginal;
        public ImageSource _cachedProcessed;

        // 히스토그램 결과 데이터 저장용(팝업창 전송용)
        public float[] LastHistogramData { get; private set; }
        public int LastHistogramChannel { get; private set; }

        // Calibration Data memory cache
        private CalibrationData _calibData;
        private Mat _cameraMatrixMat;
        private Mat _distCoeffsMat;

        private const string CalibFileName = "calibration.json";

        public bool IsCalibrated => _calibData != null;


        // 생성자.
        public OpenCVService()
        {
            LoadCalibrationData(CalibFileName);
        }

        // 1. 캘리브레이션 실행 함수
        public double RunCalibration(List<string> filePaths, int patternW, int patternH)
        {
            // 체스보드 코너 좌표들을 담을 리스트
            List<Mat> objectPoints = new List<Mat>();
            List<Mat> imagePoints = new List<Mat>();

            // 체스보드의 3D 좌표 (z=0) 생성
            List<Point3f> objP = new List<Point3f>();
            for (int i = 0; i < patternH; i++)
            {
                for (int j = 0; j < patternW; j++)
                    objP.Add(new Point3f(j, i, 0));
            }
            Mat objPointsMat = InputArray.Create(objP).GetMat();

            OpenCvSharp.Size imageSize = new OpenCvSharp.Size();
            int successCount = 0;
            OpenCvSharp.Size patternSize = new OpenCvSharp.Size(patternW, patternH);

            foreach (var path in filePaths)
            {
                using (Mat img = Cv2.ImRead(path, ImreadModes.Grayscale))
                {
                    if (img.Empty()) continue;
                    imageSize = img.Size();

                    Point2f[] corners;
                    // 체스보드 코너 찾기
                    bool found = Cv2.FindChessboardCorners(img, patternSize, out corners);

                    if (found)
                    {
                        // 코너 위치 정밀화 (SubPixel)
                        Cv2.CornerSubPix(img, corners, new OpenCvSharp.Size(11, 11), new OpenCvSharp.Size(-1, -1),
                            new TermCriteria(CriteriaTypes.Eps | CriteriaTypes.Count, 30, 0.1));

                        imagePoints.Add(InputArray.Create(corners).GetMat());
                        objectPoints.Add(objPointsMat);
                        successCount++;
                    }
                }
            }

            if (successCount < 1) return -1.0; // 실패 시 -1 리턴

            // 카메라 캘리브레이션 수행
            Mat camMat = new Mat();
            Mat distCoeffs = new Mat();
            Mat[] rvecs, tvecs;

            double rms = Cv2.CalibrateCamera(objectPoints, imagePoints, imageSize, camMat, distCoeffs,
                out rvecs, out tvecs);

            // 결과 저장 (1차원 배열 변환)
            double[] cameraMatrixArray = new double[9];
            double[] distCoeffsArray = new double[distCoeffs.Rows * distCoeffs.Cols];

            Marshal.Copy(camMat.Data, cameraMatrixArray, 0, cameraMatrixArray.Length);
            Marshal.Copy(distCoeffs.Data, distCoeffsArray, 0, distCoeffsArray.Length);

            _calibData = new CalibrationData
            {
                CameraMatrix = cameraMatrixArray,
                DistCoeffs = distCoeffsArray,
                ImageWidth = imageSize.Width,
                ImageHeight = imageSize.Height
            };

            // 외부 CalibrationData 클래스 사용하여 저장
            _calibData.Save(CalibFileName);

            // Mat 객체 갱신
            UpdateCalibrationMatrices();

            return rms; // RMS 오차 반환
        }

        private void LoadCalibrationData(string path)
        {
            var data = CalibrationData.Load(path);
            if (data != null)
            {
                _calibData = data;
                UpdateCalibrationMatrices();
            }
        }

        private void UpdateCalibrationMatrices()
        {
            if (_calibData == null) return;

            // 1. 카메라 매트릭스 (3x3)
            _cameraMatrixMat = new Mat(3, 3, MatType.CV_64FC1);
            Marshal.Copy(_calibData.CameraMatrix, 0, _cameraMatrixMat.Data, _calibData.CameraMatrix.Length);

            // 2. 왜곡 계수 (Nx1)
            _distCoeffsMat = new Mat(_calibData.DistCoeffs.Length, 1, MatType.CV_64FC1);
            Marshal.Copy(_calibData.DistCoeffs, 0, _distCoeffsMat.Data, _calibData.DistCoeffs.Length);
        }


        // 2. 왜곡 보정 적용 함수
        // isCorrected가 true면 Undistort 수행, false면 원본 리턴
        public void ApplyLensCorrection(bool isCorrected)
        {
            if (_srcImage == null) return;

            if (isCorrected && IsCalibrated && _cameraMatrixMat != null && _distCoeffsMat != null)
            {
                Mat undistorted = new Mat();
                // 원본 매트릭스 사용하여 비율 유지
                Cv2.Undistort(_srcImage, undistorted, _cameraMatrixMat, _distCoeffsMat, _cameraMatrixMat);

                if (_destImage != null) _destImage.Dispose();
                _destImage = undistorted;
            }
            else
            {
                if (_destImage != null) _destImage.Dispose();
                _destImage = _srcImage.Clone();
            }
            UpdateCachedImages();
        }

        // 화면 갱신용 헬퍼
        private void UpdateCachedImages()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // 원본은 그대로 유지하거나 필요 시 업데이트
                // _cachedOriginal = _srcImage.ToWriteableBitmap(); 

                // 결과 이미지 갱신
                _cachedProcessed = _destImage.ToWriteableBitmap();
            });
        }





        public void CropImage(int x, int y, int w, int h)
        {
            if (_srcImage == null) return;

            OpenCvSharp.Rect roi = new OpenCvSharp.Rect(x, y, w, h);

            Mat newSrc = new Mat(_srcImage, roi).Clone();
            _srcImage.Dispose();
            _srcImage = newSrc;

            if (_destImage != null) _destImage.Dispose();
            _destImage = _srcImage.Clone();

            _cachedOriginal = _srcImage.ToWriteableBitmap();
            _cachedProcessed = _destImage.ToWriteableBitmap();
        }

        public void SaveRoiImage(string filePath, int x, int y, int w, int h)
        {
            if (_srcImage == null) return;
            OpenCvSharp.Rect roi = new OpenCvSharp.Rect(x, y, w, h);

            // 이미지 범위 체크
            if (roi.X < 0) roi.X = 0;
            if (roi.Y < 0) roi.Y = 0;
            if (roi.X + roi.Width > _srcImage.Width) roi.Width = _srcImage.Width - roi.X;
            if (roi.Y + roi.Height > _srcImage.Height) roi.Height = _srcImage.Height - roi.Y;

            using (Mat roiMat = new Mat(_srcImage, roi))
            {
                roiMat.SaveImage(filePath);
            }
        }

        // [신규] 처리된 결과 이미지 전체 저장
        public void SaveProcessedImage(string filePath)
        {
            if (_destImage == null || _destImage.IsDisposed) return;
            _destImage.SaveImage(filePath);
        }

        public async Task LoadImageAsync(string filePath)
        {
            await Task.Run(() =>
            {
                var img = Cv2.ImRead(filePath, ImreadModes.Color);
                _srcImage = img;
                _destImage = _srcImage.Clone();
            });

            await Application.Current.Dispatcher.InvokeAsync(() => 
            {
                _cachedOriginal = _srcImage.ToWriteableBitmap();
                _cachedProcessed = _destImage.ToWriteableBitmap();
            });
        }

        public async Task<string> ProcessImageAsync(string algorithm, AlgorithmParameters? parameters)
        {
            if (_srcImage == null || _srcImage.IsDisposed) return "Non Image";
            string resultMessage = "Processing Complete";

            // [추가] 히스토그램 분석인 경우 _destImage를 덮어쓰지 않기 위해 플래그 사용
            bool updateDisplayImage = true;

            await Task.Run(() => 
            {
                if (algorithm != "Histogram")
                {
                    if (_destImage != null) _destImage.Dispose();
                    _destImage = _srcImage.Clone();
                }

                switch (algorithm)
                {

                    case "Threshold":
                        if (parameters is ThresholdParams thParams)
                        {
                            using (Mat gray = new Mat())
                            {
                                Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);
                                Cv2.InRange(gray, new Scalar(thParams.ThresholdValue), new Scalar(thParams.ThresholdMax), _destImage);

                                resultMessage += $": {algorithm}";
                            }
                        }
                        break;

                    case "Otsu Threshold":
                        if (parameters is OtsuParams otsuParams)
                        {
                            using (Mat gray = new Mat())
                            {
                                Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                ThresholdTypes type = otsuParams.SelectedType | ThresholdTypes.Otsu;
                                double otsuVal = Cv2.Threshold(gray, _destImage, 0, 255, type);

                                resultMessage += $": {algorithm} ({otsuParams.SelectedType}, Auto val: {otsuVal})";
                            }
                        }
                        break;

                    case "Adaptive Threshold":
                        if (parameters is AdaptiveThresholdParams adParams)
                        {
                            using (Mat gray = new Mat())
                            {
                                Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);
                                Cv2.AdaptiveThreshold(gray, _destImage, 255, 
                                    adParams.AdaptiveMethod, 
                                    adParams.ThresholdType, 
                                    adParams.BlockSize, 
                                    adParams.ConstantC);

                                resultMessage += $": {algorithm} (Block Size: {adParams.BlockSize}, C: {adParams.ConstantC})";
                            }
                        }
                        break;

                    case "Histogram":
                        if (parameters is HistogramParams histParams)
                        {
                            // 메인 화면 이미지를 업데이트 하지 않음
                            updateDisplayImage = false;

                            // 1. 소스 준비 (채널 분리)
                            Mat[] channels = Cv2.Split(_srcImage);
                            Mat source = new Mat();
                            int channelIdx = (int)histParams.Channel;

                            // 이미지가 1채널(Gray)인데 RGB 채널 요청 시 예외 처리
                            if (channels.Length == 1)
                            {
                                source = channels[0];
                                channelIdx = 0;
                            }
                            else if (channelIdx < channels.Length)
                            {
                                source = channels[channelIdx];
                            }
                            else
                            {
                                source = channels[0]; // Fallback
                            }

                            // 2. 마스크 생성
                            Mat mask = null;
                            if (histParams.MaskMode != HistogramMaskMode.None)
                            {
                                mask = new Mat(source.Size(), MatType.CV_8UC1, Scalar.All(0));
                                int w = source.Width;
                                int h = source.Height;

                                if (histParams.MaskMode == HistogramMaskMode.CenterCircle)
                                {
                                    Cv2.Circle(mask, w / 2, h / 2, Math.Min(w, h) / 3, Scalar.All(255), -1);
                                }
                                else if (histParams.MaskMode == HistogramMaskMode.LeftHalf)
                                {
                                    Cv2.Rectangle(mask, new OpenCvSharp.Rect(0, 0, w / 2, h), Scalar.All(255), -1);
                                }
                                else if (histParams.MaskMode == HistogramMaskMode.RightHalf)
                                {
                                    Cv2.Rectangle(mask, new OpenCvSharp.Rect(w / 2, 0, w / 2, h), Scalar.All(255), -1);
                                }
                            }

                            // 3. 히스토그램 계산
                            Mat hist = new Mat();
                            int[] histSize = { histParams.HistSize };
                            Rangef[] ranges = { new Rangef(histParams.RangeMin, histParams.RangeMax) };

                            Cv2.CalcHist(new[] { source }, new[] { 0 }, mask, hist, 1, histSize, ranges);

                            // 4. 데이터 정규화 (그래프 그리기용) 및 저장
                            Cv2.Normalize(hist, hist, 0, 255, NormTypes.MinMax);

                            // 팝업창 전달용 원본 데이터 복사
                            float[] rawData = new float[histParams.HistSize];
                            hist.GetArray(out rawData);
                            LastHistogramData = rawData;
                            LastHistogramChannel = channelIdx;

                            // 사용한 리소스 정리
                            if (mask != null) mask.Dispose();
                            hist.Dispose();
                            foreach (var m in channels) m.Dispose();

                            resultMessage += $": Histogram ({histParams.Channel})";
                        }
                        break;

                    // Normalize 기능 구현
                    case "Normalize":
                        if (parameters is NormalizeParams normParams)
                        {
                            // 1. [정규화 실행]
                            // 입력 이미지(_srcImage)를 정규화하여 결과 이미지(_destImage)에 저장
                            // alpha: 하한값 또는 기준값
                            // beta: 상한값 (MinMax일 때)
                            // type: 정규화 방식 (MinMax, L1, L2 등)
                            Cv2.Normalize(_srcImage, _destImage,
                                normParams.Alpha,
                                normParams.Beta,
                                normParams.NormType);

                            // 2. [히스토그램 계산]
                            // 정규화된 결과 이미지(_destImage)의 분포 변화를 확인하기 위해
                            // 히스토그램 데이터를 계산하여 팝업용 변수(LastHistogramData)에 저장합니다.
                            CalculateHistogramForPopup(_destImage);

                            resultMessage += $": Normalize ({normParams.NormType}, A:{normParams.Alpha}, B:{normParams.Beta})";
                        }
                        break;

                    case "Equalize":
                        if (parameters is EqualizeParams)
                        {
                            // 1. [그레이스케일 변환] EqualizeHist는 그레이스케일 이미지에만 적용 가능
                            using (Mat gray = new Mat())
                            {
                                Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                //Cv2.ImWrite("./GrayImage.png", gray);

                                // 2. [히스토그램 평활화 실행]
                                Cv2.EqualizeHist(gray, _destImage);

                                // 3. [히스토그램 계산]
                                // 평활화된 결과 이미지(_destImage)의 분포 변화를 확인하기 위해
                                // 히스토그램 데이터를 계산하여 팝업용 변수(LastHistogramData)에 저장합니다.
                                CalculateHistogramForPopup(_destImage);

                                // 4. [결과 이미지 채널 변경]
                                // _destImage가 Gray 이미지이므로, 디스플레이를 위해 BGR로 변환합니다.
                                // (WPF ImageSource로 변환 시 BGR 형식이 일반적임)
                                Cv2.CvtColor(_destImage, _destImage, ColorConversionCodes.GRAY2BGR);

                                resultMessage += $": Equalize";
                            }
                        }
                        break;

                    case "CLAHE":
                        if (parameters is ClaheParams claheParams)
                        {
                            // 1. [그레이스케일 변환] CLAHE는 그레이스케일 이미지에 적용합니다.
                            using (Mat gray = new Mat())
                            {
                                Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                // 2. [CLAHE 생성 및 설정]
                                using (var clahe = Cv2.CreateCLAHE(claheParams.ClipLimit, new OpenCvSharp.Size(claheParams.TileGridSize, claheParams.TileGridSize)))
                                {
                                    // 3. [CLAHE 적용]
                                    clahe.Apply(gray, _destImage);
                                }

                                // 4. [히스토그램 계산]
                                CalculateHistogramForPopup(_destImage);

                                // 5. [결과 이미지 채널 변경] 디스플레이용 BGR 변환
                                Cv2.CvtColor(_destImage, _destImage, ColorConversionCodes.GRAY2BGR);

                                resultMessage += $": CLAHE (Clip:{claheParams.ClipLimit}, Grid:{claheParams.TileGridSize})";
                            }
                        }
                        break;

                    // [신규] Geometric Transformation 통합 구현
                    case "Geometric Transformation":
                        if (parameters is GeometricParams geoParams)
                        {
                            // 1. 회전 및 스케일 행렬 생성 (GetRotationMatrix2D 사용)
                            // 중심점: 이미지의 정중앙
                            Point2f center = new Point2f(_srcImage.Width / 2.0f, _srcImage.Height / 2.0f);
                            Mat matrix = Cv2.GetRotationMatrix2D(center, geoParams.Angle, geoParams.Scale);

                            // 2. 이동(Translation) 변환 추가
                            // 회전 행렬의 [0, 2]는 X축 이동, [1, 2]는 Y축 이동 성분입니다.
                            // 기존 회전/스케일 변환에 사용자가 입력한 이동 값을 더해줍니다.
                            matrix.Set(0, 2, matrix.At<double>(0, 2) + geoParams.MoveX);
                            matrix.Set(1, 2, matrix.At<double>(1, 2) + geoParams.MoveY);

                            // 3. warpAffine 적용
                            // 보간법(Interpolation)도 파라미터에서 받아와 적용합니다.
                            // BorderTypes.Constant: 빈 공간은 검은색으로 채움
                            Cv2.WarpAffine(_srcImage, _destImage, matrix, _srcImage.Size(),
                                geoParams.Interpolation, BorderTypes.Constant, Scalar.All(0));

                            matrix.Dispose();
                            resultMessage += $": Geometric (Move:{geoParams.MoveX},{geoParams.MoveY} | Rot:{geoParams.Angle} | Scale:{geoParams.Scale})";
                        }
                        break;

                    case "Affine Transform":
                        if (parameters is AffineParams affineParams)
                        { 
                            // 3개의 점이 유효한지 확인
                            if(affineParams.Pt1.X == 0 && affineParams.Pt1.Y == 0 ||
                               affineParams.Pt2.X == 0 && affineParams.Pt2.Y == 0 ||
                               affineParams.Pt3.X == 0 && affineParams.Pt3.Y == 0)
                            {
                                resultMessage = "Affine: 3개의 점을 지정해 주세요.";
                                break;
                            }
                            else
                            {
                                // 입력 점 3개 설정
                                Point2f[] srcPoints = new Point2f[]
                                { 
                                    affineParams.Pt1,
                                    affineParams.Pt2,
                                    affineParams.Pt3
                                };

                                // 출력 점 3개 설정.
                                // 일반적으로 원본 이미지의 좌상단, 우상단, 좌하단으로 매핑하지만,
                                // 사용자가 선택한 3개의 점이 이루는 평행사변형 영역이 직사각형 형태로 퍼지게 됨.
                                Point2f[] dstPoionts = new Point2f[]
                                {
                                    new Point2f(0, 0),                  // 좌상단
                                    new Point2f(_srcImage.Width, 0),    // 우상단 (w, 0)
                                    new Point2f(0, _srcImage.Height)    // 좌하단 (0, h)
                                };

                                // Affine 변환 행렬 계산
                                Mat affineMatrix = Cv2.GetAffineTransform(srcPoints, dstPoionts);
                                // Affine 변환 적용
                                Cv2.WarpAffine(_srcImage, _destImage, affineMatrix, _srcImage.Size(),
                                    affineParams.Interpolation, BorderTypes.Constant, Scalar.All(0));

                                affineMatrix.Dispose();
                                resultMessage += $": Affine Transform";
                            }
                        }
                        break;

                    case "Perspective Transform":
                        if (parameters is PerspectiveParams perspParams)
                        {
                            // 4개의 점이 유효한지 확인 (간단히 Pt4까지 찍혔는지 확인)
                            if (perspParams.Pt1 == new Point2f(0, 0) && perspParams.Pt4 == new Point2f(0, 0))
                            {
                                resultMessage = "Perspective: 4개의 점을 지정해주세요.";
                            }
                            else
                            {
                                // 1. 입력 점 4개 (사용자가 찍은 R, G, B, Y)
                                Point2f[] srcPoints = new Point2f[]
                                {
                                    perspParams.Pt1,
                                    perspParams.Pt2,
                                    perspParams.Pt3,
                                    perspParams.Pt4
                                };

                                // 2. 출력 점 4개 (매핑될 위치)
                                // 일반적인 순서: 좌상 -> 우상 -> 우하 -> 좌하 (Z 모양 혹은 시계방향)
                                // 사용자가 찍는 순서도 이와 같다고 가정합니다.
                                Point2f[] dstPoints = new Point2f[]
                                {
                                    new Point2f(0, 0),                        // 좌상단
                                    new Point2f(_srcImage.Width, 0),          // 우상단
                                    new Point2f(_srcImage.Width, _srcImage.Height), // 우하단 (Affine과 다름!)
                                    new Point2f(0, _srcImage.Height)          // 좌하단
                                };

                                // 3. Perspective 변환 행렬 계산 (3x3 행렬)
                                Mat perspectiveMatrix = Cv2.GetPerspectiveTransform(srcPoints, dstPoints);

                                // 4. warpPerspective 적용
                                Cv2.WarpPerspective(_srcImage, _destImage, perspectiveMatrix, _srcImage.Size(),
                                    perspParams.Interpolation, BorderTypes.Constant, Scalar.All(0));

                                perspectiveMatrix.Dispose();
                                resultMessage += $": Perspective Applied";
                            }
                        }
                        break;


                    case "Lens Distortion (Remap)":

#if ManualCalculate
                        #region Manual Calculation (Old)
                        if (parameters is RemapParams remapParams)
                        {
                            int w = _srcImage.Width;
                            int h = _srcImage.Height;

                            Mat mapX = new Mat(_srcImage.Size(), MatType.CV_32FC1);
                            Mat mapY = new Mat(_srcImage.Size(), MatType.CV_32FC1);

                            var indexerX = mapX.GetGenericIndexer<float>();
                            var indexerY = mapY.GetGenericIndexer<float>();

                            // --- 모드 분기 ---
                            if (remapParams.Mode == DistortionMode.SinCosWave)
                            {
                                // [모드 1] 기존 Sin/Cos 물결
                                double wavelength = remapParams.Wavelength;
                                double amplitude = remapParams.Amplitude;
                                double phase = remapParams.Phase * (Math.PI / 180.0);

                                Parallel.For(0, h, y =>
                                {
                                    for (int x = 0; x < w; x++)
                                    {
                                        float newX = (float)(x + amplitude * Math.Sin(y / wavelength + phase));
                                        float newY = (float)(y + amplitude * Math.Cos(x / wavelength + phase));
                                        indexerX[y, x] = newX;
                                        indexerY[y, x] = newY;
                                    }
                                });
                                resultMessage += $": Wave (W:{wavelength}, A:{amplitude})";
                            }
                            else if (remapParams.Mode == DistortionMode.LensSimulate)
                            {
                                // [모드 2] 볼록/오목 렌즈
                                float cx = remapParams.Center.X;
                                float cy = remapParams.Center.Y;
                                double exp = remapParams.Exponent;
                                double maxRadius = (Math.Min(w, h) / 2.0) * remapParams.Scale;
                                if (maxRadius < 1.0) maxRadius = 1.0;

                                Parallel.For(0, h, y =>
                                {
                                    for (int x = 0; x < w; x++)
                                    {
                                        double dx = x - cx;
                                        double dy = y - cy;
                                        double r = Math.Sqrt(dx * dx + dy * dy);

                                        if (r < maxRadius)
                                        {
                                            double rNorm = r / maxRadius;
                                            double rNewNorm = Math.Pow(rNorm, exp);
                                            double rNew = rNewNorm * maxRadius;
                                            double scaleFactor = (r == 0) ? 1.0 : (rNew / r);

                                            indexerX[y, x] = (float)(cx + dx * scaleFactor);
                                            indexerY[y, x] = (float)(cy + dy * scaleFactor);
                                        }
                                        else
                                        {
                                            indexerX[y, x] = x;
                                            indexerY[y, x] = y;
                                        }
                                    }
                                });
                                resultMessage += $": Lens (Exp:{exp:F2}, Scale:{remapParams.Scale:P0})";
                            }

                            // Remap 적용 (공통)
                            Cv2.Remap(_srcImage, _destImage, mapX, mapY,
                                remapParams.Interpolation, BorderTypes.Constant, Scalar.All(0));

                            mapX.Dispose();
                            mapY.Dispose();
                        }
                        #endregion
#else
                        #region Polar Method (New)
                        if (parameters is RemapParams remapParams)
                        {
                            int w = _srcImage.Width;
                            int h = _srcImage.Height;

                            // Remap을 위한 최종 맵 (32비트 float 필수)
                            Mat mapX = new Mat(_srcImage.Size(), MatType.CV_32FC1);
                            Mat mapY = new Mat(_srcImage.Size(), MatType.CV_32FC1);

                            // --- 모드 분기 ---
                            if (remapParams.Mode == DistortionMode.SinCosWave)
                            {
                                // [기존 방식 유지] Sin/Cos 물결 효과
                                var indexerX = mapX.GetGenericIndexer<float>();
                                var indexerY = mapY.GetGenericIndexer<float>();

                                double wavelength = remapParams.Wavelength;
                                double amplitude = remapParams.Amplitude;
                                double phase = remapParams.Phase * (Math.PI / 180.0);

                                Parallel.For(0, h, y =>
                                {
                                    for (int x = 0; x < w; x++)
                                    {
                                        float newX = (float)(x + amplitude * Math.Sin(y / wavelength + phase));
                                        float newY = (float)(y + amplitude * Math.Cos(x / wavelength + phase));
                                        indexerX[y, x] = newX;
                                        indexerY[y, x] = newY;
                                    }
                                });
                                resultMessage += $": Wave (W:{wavelength}, A:{amplitude})";
                            }
                            else if (remapParams.Mode == DistortionMode.LensSimulate)
                            {
                                // [신규 방식 적용] CartToPolar & PolarToCart 사용
                                float cx = remapParams.Center.X;
                                float cy = remapParams.Center.Y;
                                double exp = remapParams.Exponent;
                                double maxRadius = (Math.Min(w, h) / 2.0) * remapParams.Scale;
                                if (maxRadius < 1.0) maxRadius = 1.0;

                                // 1. 상대 좌표(Relative Coordinates) 생성
                                // mapX, mapY에 (x - cx), (y - cy) 값을 먼저 채웁니다.
                                var indexerX = mapX.GetGenericIndexer<float>();
                                var indexerY = mapY.GetGenericIndexer<float>();

                                Parallel.For(0, h, y =>
                                {
                                    for (int x = 0; x < w; x++)
                                    {
                                        // 클릭한 직교좌표를 극좌표 변환을 위해 중심점 기준의 상대좌표로 변경
                                        indexerX[y, x] = x - cx;
                                        indexerY[y, x] = y - cy;
                                    }
                                });

                                // 2. 직교좌표(x, y) -> 극좌표(mag, ang) 변환
                                // mag: 거리(r), ang: 각도(theta)
                                using (Mat mag = new Mat())
                                using (Mat ang = new Mat())
                                {
                                    Cv2.CartToPolar(mapX, mapY, mag, ang);

                                    // 3. 거리(Magnitude)에 왜곡 효과 적용
                                    // 조건부 비선형 변환이므로 병렬 루프로 처리
                                    var indexerMag = mag.GetGenericIndexer<float>();

                                    Parallel.For(0, h, y =>
                                    {
                                        for (int x = 0; x < w; x++)
                                        {
                                            float r = indexerMag[y, x];

                                            // 설정된 반지름 안쪽만 왜곡
                                            if (r < maxRadius)
                                            {
                                                // 정규화: 0.0 ~ 1.0
                                                float rNorm = r / (float)maxRadius;

                                                // 왜곡 적용: r_new = r_norm ^ exp
                                                // (Inverse Mapping 원리에 따라 exp > 1이면 확대(볼록), exp < 1이면 축소(오목))
                                                float rNewNorm = (float)Math.Pow(rNorm, exp);

                                                // 실제 거리로 복원
                                                float rNew = rNewNorm * (float)maxRadius;

                                                indexerMag[y, x] = rNew;
                                            }
                                        }
                                    });

                                    // 4. 극좌표(mag, ang) -> 직교좌표(mapX, mapY) 복원
                                    // 이 시점에서 mapX, mapY에는 왜곡된 상대 좌표가 들어갑니다.
                                    Cv2.PolarToCart(mag, ang, mapX, mapY);
                                }

                                // 5. 절대 좌표로 변환 (중심점 더하기)
                                // Remap 함수는 이미지 상의 절대 좌표(0~Width)를 필요로 합니다.
                                // Cv2.Add를 사용하여 행렬 전체에 스칼라 값을 더합니다. (루프보다 빠르고 간결함)
                                Cv2.Add(mapX, new Scalar(cx), mapX);
                                Cv2.Add(mapY, new Scalar(cy), mapY);

                                resultMessage += $": Lens (Polar Method, Exp:{exp:F2})";
                            }

                            // 6. Remap 적용 (공통)
                            Cv2.Remap(_srcImage, _destImage, mapX, mapY,
                                remapParams.Interpolation, BorderTypes.Constant, Scalar.All(0));

                            mapX.Dispose();
                            mapY.Dispose();
                        }
                        #endregion
#endif
                        break;

                    case "Camera Calibration":
                        if (IsCalibrated && _cameraMatrixMat != null && _distCoeffsMat != null)
                        {
                            // Apply 버튼 클릭 시: 왜곡 보정 수행
                            Cv2.Undistort(_srcImage, _destImage, _cameraMatrixMat, _distCoeffsMat, _cameraMatrixMat);
                            resultMessage = "Undistort Applied (Calibration Data Used)";
                        }
                        else
                        {
                            resultMessage = "Error: No Calibration Data. Please calibrate first.";
                        }
                        break;

                    case "Manual Filter":
                        if (parameters is ManualFilterParams filterParams)
                        {
                            // kernel 행렬 생성 : Mat 클래스의 생성자가 public이 아니라서 외부에서 직접 호출 할수 없어 using Marshal로 데이터 복사.
                            // 먼저 Mat 객체 (kernel)를 생성한 후, Marshal.Copy를 사용하여 float 배열 데이터를 Mat의 Data 포인터로 복사합니다.
                            using (Mat kernel = new Mat(3, 3, MatType.CV_32F))
                            {
                                Marshal.Copy(filterParams.KernelData, 0, kernel.Data, filterParams.KernelData.Length);
                                OpenCvSharp.Point anchor = new OpenCvSharp.Point(filterParams.AnchorX, filterParams.AnchorY);

                                // ddepth 결정 (Edge 검출 시 음수 표현을 위해 16S 사용)
                                MatType ddepth = -1; // 기본값
                                if(filterParams.SelectedKernelType == FilterKernelType.Edge)
                                    ddepth = MatType.CV_16S;

                                using (Mat tempDst = new Mat())
                                {
                                    Cv2.Filter2D(_srcImage, tempDst, ddepth, kernel, anchor, filterParams.Delta, filterParams.BorderType);

                                    // 결과 처리 (음수 값 처리)
                                    if(ddepth == MatType.CV_16S)
                                        Cv2.ConvertScaleAbs(tempDst, _destImage);
                                    else
                                        tempDst.CopyTo(_destImage);
                                }
                            }
                            resultMessage += $": {filterParams.SelectedKernelType} Filter";
                        }
                        break;

                    case "Auto Filter":
                        if (parameters is AutoFilterParams autoParams)
                        {
                            int k = autoParams.KernelSize;

                            switch (autoParams.SelectedFilterType)
                            {
                                case AutoFilterType.AverageBlur:
                                    // 가장 기본적인 평균 블러
                                    Cv2.Blur(_srcImage, _destImage, new OpenCvSharp.Size(k, k));
                                    resultMessage += $": Blur (Kernel: {k}x{k})";
                                    break;

                                case AutoFilterType.BoxFilter:
                                    // BoxFilter (normalized=true이면 Blur와 동일)
                                    // ddepth = -1 (입력과 동일)
                                    Cv2.BoxFilter(_srcImage, _destImage, -1, new OpenCvSharp.Size(k, k), normalize: true);
                                    resultMessage += $": BoxFilter (Kernel: {k}x{k})";
                                    break;

                                case AutoFilterType.GaussianBlur:
                                    // Gaussian Blur
                                    Cv2.GaussianBlur(_srcImage, _destImage, new OpenCvSharp.Size(k, k),
                                        autoParams.SigmaX, autoParams.SigmaY);
                                    resultMessage += $": Gaussian (Kernel: {k}x{k}, Sigma: {autoParams.SigmaX:F1}/{autoParams.SigmaY:F1})";
                                    break;

                                case AutoFilterType.MedianBlur:
                                    // Median Blur (소금후추 노이즈 제거에 탁월)
                                    // ksize는 1보다 큰 홀수여야 함
                                    if (k % 2 == 0) k++;
                                    if (k < 1) k = 1;

                                    Cv2.MedianBlur(_srcImage, _destImage, k);
                                    resultMessage += $": Median (Kernel: {k})";
                                    break;

                                case AutoFilterType.BilateralFilter:
                                    // Bilateral Filter (엣지 보존 스무딩)
                                    // 매우 느릴 수 있으므로 주의. srcImage가 Color여야 함.
                                    Cv2.BilateralFilter(_srcImage, _destImage,
                                        autoParams.Diameter,
                                        autoParams.SigmaColor,
                                        autoParams.SigmaSpace);
                                    resultMessage += $": Bilateral (d:{autoParams.Diameter}, sColor:{autoParams.SigmaColor}, sSpace:{autoParams.SigmaSpace})";
                                    break;
                            }
                        }
                        break;


                    case "Edge Detection":
                        if (parameters is EdgeDetectionParams edgeParams)
                        {
                            #region First Version
                            /*
                            using (Mat gray = new Mat())
                            {
                                // 1. 그레이스케일 변환
                                Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                switch (edgeParams.SelectedType)
                                {
                                    case EdgeDetectionType.BasicDifferential:

                                        // 기본 미분 필터 (Sobel과 유사, 단순 인접 픽셀 차이 커널)
                                        // OpenCvSharp4 버전부터는 Mat 생성자에 직접 C# 배열(Array)을 전달하는 방식이 protected 또는 internal로 변경되어 외부에서 직접 호출할 수 없음.
                                        //using (Mat kernelX = new Mat(3, 3, MatType.CV_32F, new float[] { 0, 0, 0, -1, 1, 0, 0, 0, 0 }))

                                        using (Mat kernelX = new Mat(3, 3, MatType.CV_32F))
                                        using (Mat kernelY = new Mat(3, 3, MatType.CV_32F))
                                        {
                                            float[] dataX = { 0, 0, 0, -1, 1, 0, 0, 0, 0 };
                                            float[] dataY = { 0, -1, 0, 0, 1, 0, 0, 0, 0 };
                                            Marshal.Copy(dataX, 0, kernelX.Data, dataX.Length);
                                            Marshal.Copy(dataY, 0, kernelY.Data, dataY.Length);

                                            using (Mat dx = new Mat())
                                            using (Mat dy = new Mat())
                                            {
                                                Cv2.Filter2D(gray, dx, MatType.CV_16S, kernelX);
                                                Cv2.Filter2D(gray, dy, MatType.CV_16S, kernelY);
                                                // 절대값 변환 및 합성
                                                Cv2.AddWeighted(dx.Abs(), 0.5, dy.Abs(), 0.5, 0, _destImage);
                                            }
                                        }
                                        
                                       break;

                                    case EdgeDetectionType.Roberts:
                                        // Roberts 교차 미분 필터
                                        using (Mat kernelX = new Mat(2, 2, MatType.CV_32F))
                                        using (Mat KernelY = new Mat(2, 2, MatType.CV_32F))
                                        {
                                            float[] dataX = { 1, 0, 0, -1 };
                                            float[] dataY = { 0, 1, -1, 0 };
                                            Marshal.Copy(dataX, 0, kernelX.Data, dataX.Length);
                                            Marshal.Copy(dataY, 0, KernelY.Data, dataY.Length);
                                            using (Mat dx = new Mat())
                                            using (Mat dy = new Mat())
                                            {
                                                Cv2.Filter2D(gray, dx, MatType.CV_16S, kernelX);
                                                Cv2.Filter2D(gray, dy, MatType.CV_16S, KernelY);
                                                Cv2.AddWeighted(dx.Abs(), 0.5, dy.Abs(), 0.5, 0, _destImage);
                                            }
                                        }
                                        break;

                                    case EdgeDetectionType.Prewitt:
                                        // 프리윗 필터
                                        using (Mat kernelX = new Mat(3, 3, MatType.CV_32F))
                                        using (Mat kernelY = new Mat(3, 3, MatType.CV_32F))
                                        {
                                            float[] dataX = { -1, 0, 1, -1, 0, 1, -1, 0, 1 };
                                            float[] dataY = { -1, -1, -1, 0, 0, 0, 1, 1, 1 };
                                            Marshal.Copy(dataX, 0, kernelX.Data, dataX.Length);
                                            Marshal.Copy(dataY, 0, kernelY.Data, dataY.Length);

                                            using (Mat dx = new Mat())
                                            using (Mat dy = new Mat())
                                            {
                                                Cv2.Filter2D(gray, dx, MatType.CV_16S, kernelX);
                                                Cv2.Filter2D(gray, dy, MatType.CV_16S, kernelY);
                                                Cv2.AddWeighted(dx.Abs(), 0.5, dy.Abs(), 0.5, 0, _destImage);
                                            }
                                        }
                                        break;

                                    case EdgeDetectionType.Sobel:
                                        // 소벨 필터
                                        using (Mat dx = new Mat())
                                        using (Mat dy = new Mat())
                                        {
                                            Cv2.Sobel(gray, dx, MatType.CV_16S, 1, 0, edgeParams.KSize, edgeParams.Scale, edgeParams.Delta);
                                            Cv2.Sobel(gray, dy, MatType.CV_16S, 0, 1, edgeParams.KSize, edgeParams.Scale, edgeParams.Delta);
                                            Cv2.AddWeighted(dx.Abs(), 0.5, dy.Abs(), 0.5, 0, _destImage);
                                        }
                                        break;

                                    case EdgeDetectionType.Scharr:
                                        // 샤르 필터 (소벨보다 정밀함, KSize는 3으로 고정됨)
                                        using (Mat dx = new Mat())
                                        using (Mat dy = new Mat())
                                        {
                                            Cv2.Scharr(gray, dx, MatType.CV_16S, 1, 0, edgeParams.Scale, edgeParams.Delta);
                                            Cv2.Scharr(gray, dy, MatType.CV_16S, 0, 1, edgeParams.Scale, edgeParams.Delta);
                                            Cv2.AddWeighted(dx.Abs(), 0.5, dy.Abs(), 0.5, 0, _destImage);
                                        }
                                        break;

                                    case EdgeDetectionType.Laplacian:
                                        // 6. 라플라시안 (2차 미분)
                                        using (Mat lap = new Mat())
                                        {
                                            Cv2.Laplacian(gray, lap, MatType.CV_16S, edgeParams.KSize, edgeParams.Scale, edgeParams.Delta);
                                            Cv2.ConvertScaleAbs(lap, _destImage);
                                        }
                                        break;

                                    case EdgeDetectionType.Canny:
                                        // 7. 캐니 엣지
                                        Cv2.Canny(gray, _destImage, edgeParams.CannyTh1, edgeParams.CannyTh2, edgeParams.KSize);
                                        break;

                                }
                            }
                            */
                            #endregion

                            #region Second Version

                            using (Mat gray = new Mat())
                            {
                                Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                // 사용자가 조절하는 Scale과 Delta
                                // 팁: 화면이 검게 나오면 Scale을 3.0 ~ 10.0 사이로 높여보세요.
                                double s = edgeParams.Scale;
                                double d = edgeParams.Delta;

                                switch (edgeParams.SelectedType)
                                {
                                    case EdgeDetectionType.BasicDifferential:
                                        ApplyCustomEdgeFilter(gray, _destImage,
                                            new float[] { 0, 0, 0, -1, 1, 0, 0, 0, 0 }, // X
                                            new float[] { 0, -1, 0, 0, 1, 0, 0, 0, 0 }, // Y
                                            s, d);
                                        break;

                                    case EdgeDetectionType.Roberts:
                                        ApplyCustomEdgeFilter(gray, _destImage,
                                            new float[] { 1, 0, 0, -1 }, // X
                                            new float[] { 0, 1, -1, 0 }, // Y
                                            s, d, 2); // 2x2 Kernel
                                        break;

                                    case EdgeDetectionType.Prewitt:
                                        ApplyCustomEdgeFilter(gray, _destImage,
                                            new float[] { -1, 0, 1, -1, 0, 1, -1, 0, 1 },
                                            new float[] { -1, -1, -1, 0, 0, 0, 1, 1, 1 },
                                            s, d);
                                        break;

                                    case EdgeDetectionType.Sobel:
                                        using (Mat dx = new Mat())
                                        using (Mat dy = new Mat())
                                        using (Mat dx8u = new Mat())
                                        using (Mat dy8u = new Mat())
                                        {
                                            // 16S로 미분 후 사용자의 Scale을 적용하여 8U로 변환
                                            Cv2.Sobel(gray, dx, MatType.CV_16S, 1, 0, edgeParams.KSize);
                                            Cv2.Sobel(gray, dy, MatType.CV_16S, 0, 1, edgeParams.KSize);
                                            Cv2.ConvertScaleAbs(dx, dx8u, s, d);
                                            Cv2.ConvertScaleAbs(dy, dy8u, s, d);
                                            Cv2.AddWeighted(dx8u, 1.0, dy8u, 1.0, 0, _destImage);
                                        }
                                        break;

                                    case EdgeDetectionType.Scharr:
                                        using (Mat dx = new Mat())
                                        using (Mat dy = new Mat())
                                        using (Mat dx8u = new Mat())
                                        using (Mat dy8u = new Mat())
                                        {
                                            Cv2.Scharr(gray, dx, MatType.CV_16S, 1, 0);
                                            Cv2.Scharr(gray, dy, MatType.CV_16S, 0, 1);
                                            Cv2.ConvertScaleAbs(dx, dx8u, s, d);
                                            Cv2.ConvertScaleAbs(dy, dy8u, s, d);
                                            Cv2.AddWeighted(dx8u, 1.0, dy8u, 1.0, 0, _destImage);
                                        }
                                        break;

                                    case EdgeDetectionType.Laplacian:
                                        using (Mat lap = new Mat())
                                        {
                                            Cv2.Laplacian(gray, lap, MatType.CV_16S, edgeParams.KSize);
                                            Cv2.ConvertScaleAbs(lap, _destImage, s, d);
                                        }
                                        break;

                                    case EdgeDetectionType.Canny:
                                        Cv2.Canny(gray, _destImage, edgeParams.CannyTh1, edgeParams.CannyTh2, edgeParams.KSize);
                                        break;
                                }
                                resultMessage += $": {edgeParams.SelectedType}";
                            }
                        #endregion

                        }
                        break;

                    case "Morphology":
                        if (parameters is MorphologyParams mParams)
                        {
                            // 1. 커널(구조 요소) 생성
                            using (Mat kernel = Cv2.GetStructuringElement(mParams.KernelShape, new OpenCvSharp.Size(mParams.KernelSize, mParams.KernelSize)))
                            {
                                // 2. 연산 타입 매핑
                                MorphTypes morphType = MorphTypes.Erode;
                                switch (mParams.SelectedType)
                                {
                                    case MorphologyType.Erode: morphType = MorphTypes.Erode; break;
                                    case MorphologyType.Dilate: morphType = MorphTypes.Dilate; break;
                                    case MorphologyType.Opening: morphType = MorphTypes.Open; break;
                                    case MorphologyType.Closing: morphType = MorphTypes.Close; break;
                                    case MorphologyType.Gradient: morphType = MorphTypes.Gradient; break;
                                    case MorphologyType.TopHat: morphType = MorphTypes.TopHat; break;
                                    case MorphologyType.BlackHat: morphType = MorphTypes.BlackHat; break;
                                }

                                // 3. 모폴로지 연산 실행
                                Cv2.MorphologyEx(_srcImage, _destImage, morphType, kernel, iterations: mParams.Iterations);

                                resultMessage += $": {mParams.SelectedType} (Size:{mParams.KernelSize}, Iter:{mParams.Iterations})";
                            }
                        }
                        break;

                    case "Image Pyramid":
                        if(parameters is ImagePyramidParams pParams)
                        {
                            switch(pParams.SelectedType)
                            {
                                case ImagePyramidType.GaussianDown:
                                    // 1/2 크기로 축소 및 블러링
                                    Cv2.PyrDown(_srcImage, _destImage, borderType: pParams.BorderType);
                                    resultMessage += $": Gaussian Down (Size:{_destImage.Width}x{_destImage.Height})";
                                    break;

                                case ImagePyramidType.GaussianUp:
                                    // 2배 크기로 확대 및 블러링
                                    Cv2.PyrUp(_srcImage, _destImage, borderType: pParams.BorderType);
                                    resultMessage += $": Gaussian Up (Size: {_destImage.Width}x{_destImage.Height})";
                                    break;

                                case ImagePyramidType.Laplacian:
                                    // 라플라시안 피라미드 레이어 추출
                                    // 원리: 원본 - PyrUp(PyrDown(원본))
                                    using (Mat down = new Mat())
                                    using (Mat up = new Mat())
                                    {
                                        Cv2.PyrDown(_srcImage, down, borderType: pParams.BorderType);
                                        // PyrUp 시 원본 사이즈와 일치시키기 위해 세 번째 파라미터 전달
                                        Cv2.PyrUp(down, up, _srcImage.Size(), borderType: pParams.BorderType);

                                        // 뺄셈 연산 (엣지 성분 추출)
                                        Cv2.Subtract(_srcImage, up, _destImage);
                                        resultMessage += ": Laplacian Detail Extracted";
                                    }
                                    break;
                            }
                        }
                        break;

                    case "Contour Detection":
                        if (parameters is ContourDetectionParams cParams)
                        {
                            using (Mat gray = new Mat())
                            using (Mat binary = new Mat())
                            {
                                // 1. 그레이스케일 변환 (단일 채널 입력 확보)
                                if (_srcImage.Channels() == 1)
                                    _srcImage.CopyTo(gray);
                                else
                                    Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                // 2. 전처리 이진화 수행 (FindContours는 이진 영상을 입력으로 사용)
                                ThresholdTypes thType = cParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
                                Cv2.Threshold(gray, binary, cParams.ThresholdValue, 255, thType);

                                // 3. 외곽선(Contours) 및 계층 구조(Hierarchy) 검출
                                Cv2.FindContours(
                                    binary,
                                    out OpenCvSharp.Point[][] contours,
                                    out HierarchyIndex[] hierarchy,
                                    cParams.RetrievalMode,
                                    cParams.ApproxMethod);

                                // 4. 결과 시각화를 위해 원본이 흑백이면 컬러(BGR)로 변환
                                if (_destImage.Channels() == 1)
                                    Cv2.CvtColor(_destImage, _destImage, ColorConversionCodes.GRAY2BGR);

                                int validCount = 0;

                                // 5. 검출된 외곽선 순회 및 그리기
                                for (int i = 0; i < contours.Length; i++)
                                {
                                    double area = Cv2.ContourArea(contours[i]);
                                    if (area < cParams.MinArea) continue; // 최소 면적 미만 노이즈 제외

                                    validCount++;

                                    // 계층 구조 확인: 부모가 없으면(최외곽) 녹색, 내부 홀(자식)이면 하늘색(Cyan)으로 구분 표시
                                    bool isInnerHole = (hierarchy != null && i < hierarchy.Length && hierarchy[i].Parent != -1);
                                    Scalar contourColor = isInnerHole ? new Scalar(255, 255, 0) : new Scalar(0, 255, 0);

                                    // 외곽선 그리기
                                    Cv2.DrawContours(
                                        _destImage,
                                        contours,
                                        i,
                                        contourColor,
                                        cParams.Thickness,
                                        LineTypes.AntiAlias,
                                        hierarchy,
                                        0);

                                    // 바운딩 박스 및 객체 번호 표시 옵션 (최외곽 객체 기준)
                                    if (cParams.ShowBoundingBox && !isInnerHole)
                                    {
                                        OpenCvSharp.Rect boundRect = Cv2.BoundingRect(contours[i]);
                                        int boxThickness = Math.Max(2, cParams.Thickness - 1);
                                        double fontScale = Math.Max(0.5, _destImage.Width / 2000.0);
                                        int fontThickness = Math.Max(1, (int)Math.Round(fontScale * 2));

                                        Cv2.Rectangle(_destImage, boundRect, new Scalar(0, 0, 255), boxThickness, LineTypes.AntiAlias);

                                        string label = $"#{validCount}";
                                        int textY = Math.Max(boundRect.Y - 10, 25);
                                        Cv2.PutText(
                                            _destImage,
                                            label,
                                            new OpenCvSharp.Point(boundRect.X, textY),
                                            HersheyFonts.HersheySimplex,
                                            fontScale,
                                            new Scalar(0, 255, 255),
                                            fontThickness,
                                            LineTypes.AntiAlias);
                                    }
                                }

                                resultMessage += $": Contours={validCount}/{contours.Length} (Mode:{cParams.RetrievalMode}, Approx:{cParams.ApproxMethod})";
                            }
                        }
                        break;

                    case "Connected Components (Blob)":
                        if (parameters is ConnectedComponentsParams bParams)
                        {
                            using (Mat gray = new Mat())
                            using (Mat binary = new Mat())
                            using (Mat labels = new Mat())
                            using (Mat stats = new Mat())
                            using (Mat centroids = new Mat())
                            {
                                // 1. 그레이스케일 변환 (단일 채널 입력 확보)
                                if (_srcImage.Channels() == 1)
                                    _srcImage.CopyTo(gray);
                                else
                                    Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                // 2. 전처리 이진화 수행
                                ThresholdTypes thType = bParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
                                Cv2.Threshold(gray, binary, bParams.ThresholdValue, 255, thType);

                                // 3. ConnectedComponentsWithStats 실행 (라벨 맵, 바운딩 박스/면적 통계, 무게중심 동시 추출)
                                // 반환값 numLabels는 배경(라벨 0번)을 포함한 전체 라벨 개수
                                int numLabels = Cv2.ConnectedComponentsWithStats(
                                    binary,
                                    labels,
                                    stats,
                                    centroids,
                                    bParams.Connectivity,
                                    MatType.CV_32S);

                                // 4. 각 라벨의 유효 여부(MinArea 이상) 판별 및 고유 색상 팔레트 생성
                                Vec3b[] palette = new Vec3b[numLabels];
                                bool[] isValidLabel = new bool[numLabels];
                                palette[0] = new Vec3b(0, 0, 0); // 0번 라벨(배경)은 검은색

                                int validCount = 0;
                                for (int i = 1; i < numLabels; i++)
                                {
                                    int area = stats.At<int>(i, (int)ConnectedComponentsTypes.Area);
                                    if (area >= bParams.MinArea)
                                    {
                                        isValidLabel[i] = true;
                                        validCount++;

                                        // 시각적으로 뚜렷하게 구분되는 고유 색상 생성 (Golden Ratio 색상 분포 활용)
                                        int b = (int)((i * 67 + 90) % 180 + 75);
                                        int g = (int)((i * 131 + 140) % 180 + 75);
                                        int r = (int)((i * 197 + 50) % 180 + 75);
                                        palette[i] = new Vec3b((byte)b, (byte)g, (byte)r);
                                    }
                                    else
                                    {
                                        // 최소 면적 미만 노이즈 블롭은 배경처럼 어둡게 제외
                                        isValidLabel[i] = false;
                                        palette[i] = new Vec3b(0, 0, 0);
                                    }
                                }

                                // 5. 결과 영상 배경 준비 (ColorizeBlobs 여부에 따라 컬러 라벨 맵 또는 원본 영상 사용)
                                if (bParams.ColorizeBlobs)
                                {
                                    _destImage = new Mat(_srcImage.Size(), MatType.CV_8UC3);
                                    var labelIndexer = labels.GetGenericIndexer<int>();
                                    var destIndexer = _destImage.GetGenericIndexer<Vec3b>();

                                    int rows = labels.Rows;
                                    int cols = labels.Cols;
                                    for (int y = 0; y < rows; y++)
                                    {
                                        for (int x = 0; x < cols; x++)
                                        {
                                            int lbl = labelIndexer[y, x];
                                            destIndexer[y, x] = palette[lbl];
                                        }
                                    }
                                }
                                else
                                {
                                    if (_destImage.Channels() == 1)
                                        Cv2.CvtColor(_destImage, _destImage, ColorConversionCodes.GRAY2BGR);
                                }

                                // 6. 바운딩 박스, 무게중심(Centroid), 라벨 번호 및 픽셀 면적(Area) 표시
                                if (bParams.ShowStatsAndCentroid)
                                {
                                    int displayIdx = 0;
                                    double fontScale = Math.Max(0.5, _destImage.Width / 2200.0);
                                    int fontThickness = Math.Max(2, (int)Math.Round(fontScale * 2));
                                    int boxThickness = Math.Max(2, (int)Math.Round(fontScale * 2));
                                    int markerSize = Math.Max(12, _destImage.Width / 150);

                                    for (int i = 1; i < numLabels; i++)
                                    {
                                        if (!isValidLabel[i]) continue;
                                        displayIdx++;

                                        int left = stats.At<int>(i, (int)ConnectedComponentsTypes.Left);
                                        int top = stats.At<int>(i, (int)ConnectedComponentsTypes.Top);
                                        int width = stats.At<int>(i, (int)ConnectedComponentsTypes.Width);
                                        int height = stats.At<int>(i, (int)ConnectedComponentsTypes.Height);
                                        int area = stats.At<int>(i, (int)ConnectedComponentsTypes.Area);

                                        double cx = centroids.At<double>(i, 0);
                                        double cy = centroids.At<double>(i, 1);

                                        // 바운딩 박스 그리기 (빨간색)
                                        OpenCvSharp.Rect rect = new OpenCvSharp.Rect(left, top, width, height);
                                        Cv2.Rectangle(_destImage, rect, new Scalar(0, 0, 255), boxThickness, LineTypes.AntiAlias);

                                        // 무게중심(Centroid) 십자 마커 및 중심 원 그리기
                                        OpenCvSharp.Point centerPt = new OpenCvSharp.Point((int)Math.Round(cx), (int)Math.Round(cy));
                                        Cv2.DrawMarker(_destImage, centerPt, new Scalar(255, 255, 255), MarkerTypes.Cross, markerSize, boxThickness, LineTypes.AntiAlias);
                                        Cv2.Circle(_destImage, centerPt, Math.Max(3, boxThickness + 1), new Scalar(0, 0, 255), -1, LineTypes.AntiAlias);

                                        // 라벨 번호 및 면적(Area) 텍스트 표시
                                        string labelText = $"#{displayIdx}(A:{area})";
                                        int textY = Math.Max(top - 10, 25);
                                        Cv2.PutText(
                                            _destImage,
                                            labelText,
                                            new OpenCvSharp.Point(left, textY),
                                            HersheyFonts.HersheySimplex,
                                            fontScale,
                                            new Scalar(0, 255, 255),
                                            fontThickness,
                                            LineTypes.AntiAlias);
                                    }
                                }

                                resultMessage += $": Blobs={validCount}/{Math.Max(0, numLabels - 1)} (Conn:{bParams.Connectivity}, MinArea:{bParams.MinArea})";
                            }
                        }
                        break;

                    case "Watershed Segmentation":
                        if (parameters is WatershedParams wParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat gray = new Mat())
                            using (Mat binary = new Mat())
                            using (Mat opening = new Mat())
                            using (Mat sureBg = new Mat())
                            using (Mat dist = new Mat())
                            using (Mat sureFgFloat = new Mat())
                            using (Mat sureFg = new Mat())
                            using (Mat unknown = new Mat())
                            using (Mat markers = new Mat())
                            using (Mat stats = new Mat())
                            using (Mat centroids = new Mat())
                            {
                                // 1. 입력 영상의 3채널(BGR) 및 1채널(Gray) 확보 (Cv2.Watershed는 8비트 3채널 컬러 영상을 입력으로 요구함)
                                if (_srcImage.Channels() == 1)
                                {
                                    _srcImage.CopyTo(gray);
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                }
                                else
                                {
                                    _srcImage.CopyTo(srcBgr);
                                    Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);
                                }

                                // 2. 전처리 이진화 수행
                                ThresholdTypes thType = wParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
                                Cv2.Threshold(gray, binary, wParams.ThresholdValue, 255, thType);

                                // 3. 모폴로지 Opening 연산으로 미세 노이즈 제거 및 Dilation으로 확실한 배경(Sure Background) 영역 확보
                                int kSize = Math.Max(1, wParams.MorphKernelSize);
                                if (kSize % 2 == 0) kSize += 1;
                                using (Mat kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(kSize, kSize)))
                                {
                                    Cv2.MorphologyEx(binary, opening, MorphTypes.Open, kernel, iterations: 1);
                                    Cv2.Dilate(opening, sureBg, kernel, iterations: 3);
                                }

                                // 4. 거리 변환 (Distance Transform) 수행: 각 전경 픽셀에서 가장 가까운 배경(0)까지의 유클리드 거리(L2) 계산
                                Cv2.DistanceTransform(opening, dist, DistanceTypes.L2, DistanceTransformMasks.Mask5);
                                Cv2.MinMaxLoc(dist, out _, out double maxDist);

                                // 5. 거리 변환 최대값의 일정 비율(DistanceThresholdRatio) 이상인 중심부 봉우리만 추출하여 확실한 전경(Sure Foreground Seed) 확보
                                double distThresh = maxDist * wParams.DistanceThresholdRatio;
                                Cv2.Threshold(dist, sureFgFloat, distThresh, 255, ThresholdTypes.Binary);
                                sureFgFloat.ConvertTo(sureFg, MatType.CV_8UC1);

                                // 6. 불확실한 경계 영역 (Unknown Region = Sure Background - Sure Foreground) 계산
                                Cv2.Subtract(sureBg, sureFg, unknown);

                                // 7. 확실한 전경 씨앗(Sure Foreground)들에 대해 ConnectedComponents로 마커 번호 부여
                                // 기본 라벨: 배경=0, 씨앗 객체=1, 2, 3...
                                int numSeedLabels = Cv2.ConnectedComponentsWithStats(
                                    sureFg,
                                    markers,
                                    stats,
                                    centroids,
                                    PixelConnectivity.Connectivity8,
                                    MatType.CV_32S);

                                int objectCount = Math.Max(0, numSeedLabels - 1);

                                // 마커용 고유 색상 팔레트 생성 (마커 번호가 +1 시프트되므로 numSeedLabels + 2 크기로 준비)
                                Vec3b[] palette = new Vec3b[numSeedLabels + 2];
                                palette[0] = new Vec3b(70, 70, 70); // Unknown 영역용 어두운 회색
                                palette[1] = new Vec3b(0, 0, 0);    // 확실한 배경(1번)은 검은색
                                for (int i = 1; i < numSeedLabels; i++)
                                {
                                    int b = (int)((i * 67 + 90) % 180 + 75);
                                    int g = (int)((i * 131 + 140) % 180 + 75);
                                    int r = (int)((i * 197 + 50) % 180 + 75);
                                    palette[i + 1] = new Vec3b((byte)b, (byte)g, (byte)r);
                                }

                                // 8. Watershed 입력 규격에 맞게 마커 값 조정:
                                // - 모든 마커에 +1을 더해 확실한 배경(Sure Background)을 1로, 전경 씨앗들을 2, 3, 4...로 변경
                                // - 불확실한 경계 영역(unknown == 255)은 마커 값을 0으로 설정하여 Watershed가 침수(Flooding)시킬 대상으로 지정
                                var markerIndexer = markers.GetGenericIndexer<int>();
                                var unknownIndexer = unknown.GetGenericIndexer<byte>();
                                int rows = markers.Rows;
                                int cols = markers.Cols;

                                for (int y = 0; y < rows; y++)
                                {
                                    for (int x = 0; x < cols; x++)
                                    {
                                        int m = markerIndexer[y, x] + 1;
                                        if (unknownIndexer[y, x] == 255)
                                            m = 0;
                                        markerIndexer[y, x] = m;
                                    }
                                }

                                // 9. 선택된 DisplayMode에 따라 시각화 수행
                                if (wParams.DisplayMode == WatershedDisplayMode.DistanceTransform)
                                {
                                    // 거리 변환 맵을 0~255로 정규화한 뒤 Jet 컬러맵으로 고도(거리) 시각화
                                    using (Mat distNorm = new Mat())
                                    using (Mat dist8u = new Mat())
                                    using (Mat colorMap = new Mat())
                                    {
                                        Cv2.Normalize(dist, distNorm, 0, 255, NormTypes.MinMax);
                                        distNorm.ConvertTo(dist8u, MatType.CV_8UC1);
                                        Cv2.ApplyColorMap(dist8u, colorMap, ColormapTypes.Jet);

                                        _destImage = new Mat(_srcImage.Size(), MatType.CV_8UC3, new Scalar(0, 0, 0));
                                        colorMap.CopyTo(_destImage, opening); // 전경 영역에만 거리 컬러맵 표시
                                    }
                                    resultMessage += $": DistanceTransform (MaxDist:{maxDist:F1}, Ratio:{wParams.DistanceThresholdRatio:F2})";
                                }
                                else if (wParams.DisplayMode == WatershedDisplayMode.SureForegroundMarkers)
                                {
                                    // 침수 전 마커 상태 시각화: 배경(검정), 불확실 경계 영역(회색), 확실한 전경 씨앗 마커(고유 컬러)
                                    _destImage = new Mat(_srcImage.Size(), MatType.CV_8UC3);
                                    var destIndexer = _destImage.GetGenericIndexer<Vec3b>();

                                    for (int y = 0; y < rows; y++)
                                    {
                                        for (int x = 0; x < cols; x++)
                                        {
                                            int m = markerIndexer[y, x];
                                            if (m >= 0 && m < palette.Length)
                                                destIndexer[y, x] = palette[m];
                                            else
                                                destIndexer[y, x] = new Vec3b(0, 0, 0);
                                        }
                                    }
                                    resultMessage += $": SureForeground Seeds={objectCount} (Ratio:{wParams.DistanceThresholdRatio:F2})";
                                }
                                else
                                {
                                    // 10. Cv2.Watershed 실행! (불확실 영역 0이 인접 씨앗 마커로 채워지고, 영역이 만나는 분수령 댐 경계선은 -1로 설정됨)
                                    Cv2.Watershed(srcBgr, markers);

                                    _destImage = srcBgr.Clone();
                                    var srcIndexer = srcBgr.GetGenericIndexer<Vec3b>();
                                    var destIndexer = _destImage.GetGenericIndexer<Vec3b>();

                                    for (int y = 1; y < rows - 1; y++)
                                    {
                                        for (int x = 1; x < cols - 1; x++)
                                        {
                                            int m = markerIndexer[y, x];

                                            // 분수령 경계선(-1)이거나 인접 픽셀과 마커가 다른 경계면이면 선명한 빨간색(댐 경계선)으로 표시
                                            bool isBoundary = (m == -1) ||
                                                (m >= 2 && (markerIndexer[y, x + 1] != m || markerIndexer[y + 1, x] != m));

                                            if (isBoundary)
                                            {
                                                destIndexer[y, x] = new Vec3b(0, 0, 255);
                                                destIndexer[y - 1, x] = new Vec3b(0, 0, 255);
                                                destIndexer[y, x - 1] = new Vec3b(0, 0, 255);
                                            }
                                            else if (m >= 2 && m < palette.Length)
                                            {
                                                // 분할된 각 객체 영역 내부는 고유 컬러와 원본 영상을 블렌딩하여 색칠
                                                Vec3b orig = srcIndexer[y, x];
                                                Vec3b col = palette[m];
                                                destIndexer[y, x] = new Vec3b(
                                                    (byte)(orig.Item0 * 0.35 + col.Item0 * 0.65),
                                                    (byte)(orig.Item1 * 0.35 + col.Item1 * 0.65),
                                                    (byte)(orig.Item2 * 0.35 + col.Item2 * 0.65));
                                            }
                                        }
                                    }

                                    // 11. 분할된 마커 중심점 및 번호 표시 옵션
                                    if (wParams.ShowRegionLabels)
                                    {
                                        double fontScale = Math.Max(0.5, _destImage.Width / 2000.0);
                                        int fontThickness = Math.Max(2, (int)Math.Round(fontScale * 2));

                                        for (int i = 1; i < numSeedLabels; i++)
                                        {
                                            int left = stats.At<int>(i, (int)ConnectedComponentsTypes.Left);
                                            int top = stats.At<int>(i, (int)ConnectedComponentsTypes.Top);
                                            double cx = centroids.At<double>(i, 0);
                                            double cy = centroids.At<double>(i, 1);

                                            OpenCvSharp.Point centerPt = new OpenCvSharp.Point((int)Math.Round(cx), (int)Math.Round(cy));
                                            Cv2.Circle(_destImage, centerPt, Math.Max(4, fontThickness + 2), new Scalar(0, 0, 255), -1, LineTypes.AntiAlias);

                                            string labelText = $"#{i}";
                                            int textY = Math.Max(top - 10, 25);
                                            Cv2.PutText(
                                                _destImage,
                                                labelText,
                                                new OpenCvSharp.Point(left, textY),
                                                HersheyFonts.HersheySimplex,
                                                fontScale,
                                                new Scalar(0, 255, 255),
                                                fontThickness,
                                                LineTypes.AntiAlias);
                                        }
                                    }

                                    resultMessage += $": Watershed Regions={objectCount} (Ratio:{wParams.DistanceThresholdRatio:F2}, Kernel:{kSize})";
                                }
                            }
                        }
                        break;

                    case "GrabCut & K-Means":
                        if (parameters is GrabCutKMeansParams gkParams)
                        {
                            using (Mat srcBgr = new Mat())
                            {
                                // 1. 3채널 BGR 컬러 영상 확보
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                int rows = srcBgr.Rows;
                                int cols = srcBgr.Cols;

                                if (gkParams.SelectedMethod == ColorSegmentationMethod.KMeansClustering)
                                {
                                    // [방식 1] K-Means 색상 군집화 영역 분할 (Cv2.Kmeans)
                                    // 2차원(Rows x Cols) 3채널 영상을 (Rows * Cols) x 3 크기의 32비트 실수형(CV_32F) 2차원 행렬로 변환
                                    using (Mat reshaped = srcBgr.Reshape(1, rows * cols))
                                    using (Mat samples = new Mat())
                                    using (Mat labels = new Mat())
                                    using (Mat centers = new Mat())
                                    {
                                        reshaped.ConvertTo(samples, MatType.CV_32FC1);

                                        int k = gkParams.ClusterCountK;
                                        TermCriteria criteria = new TermCriteria(CriteriaTypes.Eps | CriteriaTypes.MaxIter, 15, 1.0);

                                        // K-Means++ 초기 중심점 알고리즘(PpCenters)으로 K개의 대표 색상 클러스터 계산
                                        double compactness = Cv2.Kmeans(
                                            samples,
                                            k,
                                            labels,
                                            criteria,
                                            gkParams.Attempts,
                                            KMeansFlags.PpCenters,
                                            centers);

                                        // 계산된 K개의 클러스터 중심 색상(B, G, R)을 byte 배열로 추출
                                        Vec3b[] clusterColors = new Vec3b[k];
                                        for (int i = 0; i < k; i++)
                                        {
                                            byte b = (byte)Math.Clamp(Math.Round(centers.At<float>(i, 0)), 0, 255);
                                            byte g = (byte)Math.Clamp(Math.Round(centers.At<float>(i, 1)), 0, 255);
                                            byte r = (byte)Math.Clamp(Math.Round(centers.At<float>(i, 2)), 0, 255);
                                            clusterColors[i] = new Vec3b(b, g, r);
                                        }

                                        // 각 픽셀을 자신이 속한 클러스터의 대표 색상으로 치환하여 영역 분할 결과 영상 생성
                                        _destImage = new Mat(srcBgr.Size(), MatType.CV_8UC3);
                                        var labelIndexer = labels.GetGenericIndexer<int>();
                                        var destIndexer = _destImage.GetGenericIndexer<Vec3b>();

                                        int idx = 0;
                                        for (int y = 0; y < rows; y++)
                                        {
                                            for (int x = 0; x < cols; x++)
                                            {
                                                int clusterIdx = labelIndexer[idx++, 0];
                                                destIndexer[y, x] = clusterColors[clusterIdx];
                                            }
                                        }

                                        resultMessage += $": K-Means Clustering (K={k}, Attempts={gkParams.Attempts})";
                                    }
                                }
                                else
                                {
                                    // [방식 2] GrabCut 사각형 ROI 기반 전경 객체 분리 추출 (Cv2.GrabCut)
                                    int marginX = Math.Max(5, (int)Math.Round(cols * (gkParams.RoiMarginPercent / 100.0)));
                                    int marginY = Math.Max(5, (int)Math.Round(rows * (gkParams.RoiMarginPercent / 100.0)));
                                    OpenCvSharp.Rect roiRect = new OpenCvSharp.Rect(
                                        marginX,
                                        marginY,
                                        Math.Max(10, cols - 2 * marginX),
                                        Math.Max(10, rows - 2 * marginY));

                                    // 고해상도 이미지에서도 빠른 응답성을 보장하기 위해 필요 시 내부 연산 해상도 최적화
                                    double scale = 1.0;
                                    int maxDim = Math.Max(cols, rows);
                                    if (maxDim > 700)
                                        scale = 700.0 / maxDim;

                                    using (Mat workImg = new Mat())
                                    using (Mat workMask = new Mat())
                                    using (Mat fullMask = new Mat())
                                    using (Mat bgdModel = new Mat())
                                    using (Mat fgdModel = new Mat())
                                    {
                                        OpenCvSharp.Rect workRect;
                                        if (scale < 1.0)
                                        {
                                            Cv2.Resize(srcBgr, workImg, new OpenCvSharp.Size((int)Math.Round(cols * scale), (int)Math.Round(rows * scale)), 0, 0, InterpolationFlags.Area);
                                            workRect = new OpenCvSharp.Rect(
                                                (int)Math.Round(roiRect.X * scale),
                                                (int)Math.Round(roiRect.Y * scale),
                                                Math.Max(5, (int)Math.Round(roiRect.Width * scale)),
                                                Math.Max(5, (int)Math.Round(roiRect.Height * scale)));
                                        }
                                        else
                                        {
                                            srcBgr.CopyTo(workImg);
                                            workRect = roiRect;
                                        }

                                        // Cv2.GrabCut 실행 (InitWithRect: 사각형 바깥은 확실한 배경 GC_BGD=0으로 초기화)
                                        Cv2.GrabCut(
                                            workImg,
                                            workMask,
                                            workRect,
                                            bgdModel,
                                            fgdModel,
                                            gkParams.GrabCutIterations,
                                            GrabCutModes.InitWithRect);

                                        if (scale < 1.0)
                                            Cv2.Resize(workMask, fullMask, srcBgr.Size(), 0, 0, InterpolationFlags.Nearest);
                                        else
                                            workMask.CopyTo(fullMask);

                                        // 결과 마스크에서 확실한 전경(GC_FGD = 1) 및 잠재적 전경(GC_PR_FGD = 3) 픽셀만 추출
                                        _destImage = new Mat(srcBgr.Size(), MatType.CV_8UC3, new Scalar(0, 0, 0));
                                        var maskIndexer = fullMask.GetGenericIndexer<byte>();
                                        var srcIndexer = srcBgr.GetGenericIndexer<Vec3b>();
                                        var destIndexer = _destImage.GetGenericIndexer<Vec3b>();

                                        int fgPixelCount = 0;
                                        for (int y = 0; y < rows; y++)
                                        {
                                            for (int x = 0; x < cols; x++)
                                            {
                                                byte m = maskIndexer[y, x];
                                                if (m == (byte)GrabCutClasses.FGD || m == (byte)GrabCutClasses.PR_FGD)
                                                {
                                                    destIndexer[y, x] = srcIndexer[y, x];
                                                    fgPixelCount++;
                                                }
                                            }
                                        }

                                        // 초기 지정된 GrabCut ROI 사각형 표시 옵션
                                        if (gkParams.ShowGrabCutRect)
                                        {
                                            int boxThickness = Math.Max(2, cols / 400);
                                            Cv2.Rectangle(_destImage, roiRect, new Scalar(0, 255, 0), boxThickness, LineTypes.AntiAlias);
                                        }

                                        double fgRatio = (fgPixelCount * 100.0) / (rows * cols);
                                        resultMessage += $": GrabCut Foreground={fgRatio:F1}% (Margin:{gkParams.RoiMarginPercent}%, Iter:{gkParams.GrabCutIterations})";
                                    }
                                }
                            }
                        }
                        break;

                    case "Hough Line Transform":
                        if (parameters is HoughLineParams hlParams)
                        {
                            using (Mat gray = new Mat())
                            using (Mat blurred = new Mat())
                            using (Mat edges = new Mat())
                            {
                                // 1. 그레이스케일 변환 및 가우시안 블러 후 Canny 엣지 추출
                                if (_srcImage.Channels() == 1)
                                    _srcImage.CopyTo(gray);
                                else
                                    Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                Cv2.GaussianBlur(gray, blurred, new OpenCvSharp.Size(3, 3), 0);
                                Cv2.Canny(blurred, edges, hlParams.CannyThreshold1, hlParams.CannyThreshold2, 3);

                                // 2. 극좌표 각도 해상도 및 최소/최대 각도 라디안 변환
                                double thetaRad = hlParams.ThetaDegrees * Math.PI / 180.0;
                                double minThetaRad = hlParams.MinThetaDegrees * Math.PI / 180.0;
                                double maxThetaRad = hlParams.MaxThetaDegrees * Math.PI / 180.0;
                                if (minThetaRad > maxThetaRad)
                                {
                                    double temp = minThetaRad;
                                    minThetaRad = maxThetaRad;
                                    maxThetaRad = temp;
                                }

                                // 3. 표준 허프 선 변환 (Cv2.HoughLines) 수행
                                LineSegmentPolar[] rawLines = Cv2.HoughLines(
                                    edges,
                                    hlParams.Rho,
                                    thetaRad,
                                    hlParams.Threshold,
                                    hlParams.Srn,
                                    hlParams.Stn);

                                // 지정된 각도 범위(MinTheta ~ MaxTheta) 내의 직선만 필터링
                                LineSegmentPolar[] lines = rawLines
                                    .Where(l => l.Theta >= minThetaRad && l.Theta <= maxThetaRad)
                                    .ToArray();

                                // 4. 결과 배경 선택 (원본 컬러 영상 또는 Canny 엣지 영상)
                                _destImage = new Mat();
                                if (hlParams.ShowCannyEdges)
                                {
                                    Cv2.CvtColor(edges, _destImage, ColorConversionCodes.GRAY2BGR);
                                }
                                else
                                {
                                    if (_srcImage.Channels() == 1)
                                        Cv2.CvtColor(_srcImage, _destImage, ColorConversionCodes.GRAY2BGR);
                                    else
                                        _srcImage.CopyTo(_destImage);
                                }

                                // 5. 검출된 (rho, theta) 극좌표 직선을 직교좌표 무한 직선으로 변환해 그리기
                                double diag = Math.Sqrt(_destImage.Cols * _destImage.Cols + _destImage.Rows * _destImage.Rows) + 100.0;
                                int lineThickness = Math.Max(1, _destImage.Cols / 450);

                                foreach (LineSegmentPolar line in lines)
                                {
                                    float rho = line.Rho;
                                    float theta = line.Theta;
                                    double a = Math.Cos(theta);
                                    double b = Math.Sin(theta);
                                    double x0 = a * rho;
                                    double y0 = b * rho;

                                    OpenCvSharp.Point pt1 = new OpenCvSharp.Point(
                                        Math.Round(x0 + diag * (-b)),
                                        Math.Round(y0 + diag * a));
                                    OpenCvSharp.Point pt2 = new OpenCvSharp.Point(
                                        Math.Round(x0 - diag * (-b)),
                                        Math.Round(y0 - diag * a));

                                    Cv2.Line(_destImage, pt1, pt2, new Scalar(0, 0, 255), lineThickness, LineTypes.AntiAlias);
                                }

                                resultMessage += $": HoughLines={lines.Length} (Thr={hlParams.Threshold}, Rho={hlParams.Rho:F1}, Theta={hlParams.ThetaDegrees:F1}°)";
                            }
                        }
                        break;

                    case "Probabilistic Hough Line":
                        if (parameters is HoughLinesPParams hpParams)
                        {
                            using (Mat gray = new Mat())
                            using (Mat blurred = new Mat())
                            using (Mat edges = new Mat())
                            {
                                // 1. 그레이스케일 변환 및 가우시안 블러 후 Canny 엣지 추출
                                if (_srcImage.Channels() == 1)
                                    _srcImage.CopyTo(gray);
                                else
                                    Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                Cv2.GaussianBlur(gray, blurred, new OpenCvSharp.Size(3, 3), 0);
                                Cv2.Canny(blurred, edges, hpParams.CannyThreshold1, hpParams.CannyThreshold2, 3);

                                // 2. 확률적 허프 선 변환 (Cv2.HoughLinesP) 수행 -> 시작점(P1)·끝점(P2) 선분 추출
                                double thetaRad = hpParams.ThetaDegrees * Math.PI / 180.0;
                                LineSegmentPoint[] segments = Cv2.HoughLinesP(
                                    edges,
                                    hpParams.Rho,
                                    thetaRad,
                                    hpParams.Threshold,
                                    hpParams.MinLineLength,
                                    hpParams.MaxLineGap);

                                // 3. 결과 배경 선택 (원본 컬러 영상 또는 Canny 엣지 영상)
                                _destImage = new Mat();
                                if (hpParams.ShowCannyEdges)
                                {
                                    Cv2.CvtColor(edges, _destImage, ColorConversionCodes.GRAY2BGR);
                                }
                                else
                                {
                                    if (_srcImage.Channels() == 1)
                                        Cv2.CvtColor(_srcImage, _destImage, ColorConversionCodes.GRAY2BGR);
                                    else
                                        _srcImage.CopyTo(_destImage);
                                }

                                // 4. 검출된 유한 선분(P1 -> P2) 및 선택적 끝점 마커 그리기
                                int lineThickness = Math.Max(2, _destImage.Cols / 400);
                                int ptRadius = Math.Max(3, _destImage.Cols / 280);

                                foreach (LineSegmentPoint seg in segments)
                                {
                                    Cv2.Line(_destImage, seg.P1, seg.P2, new Scalar(0, 255, 0), lineThickness, LineTypes.AntiAlias);
                                    if (hpParams.DrawEndpoints)
                                    {
                                        Cv2.Circle(_destImage, seg.P1, ptRadius, new Scalar(0, 0, 255), -1, LineTypes.AntiAlias);
                                        Cv2.Circle(_destImage, seg.P2, ptRadius, new Scalar(0, 0, 255), -1, LineTypes.AntiAlias);
                                    }
                                }

                                resultMessage += $": HoughLinesP Segments={segments.Length} (MinLen={hpParams.MinLineLength:F0}, MaxGap={hpParams.MaxLineGap:F0}, Thr={hpParams.Threshold})";
                            }
                        }
                        break;

                    case "Hough Circle Transform":
                        if (parameters is HoughCircleParams hcParams)
                        {
                            using (Mat gray = new Mat())
                            using (Mat blurred = new Mat())
                            {
                                // 1. 그레이스케일 변환 및 미디언 블러(5x5)로 반사 하이라이트/노이즈 억제
                                if (_srcImage.Channels() == 1)
                                    _srcImage.CopyTo(gray);
                                else
                                    Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                Cv2.MedianBlur(gray, blurred, 5);

                                // 2. Hough Gradient / GradientAlt 모드 및 Param2 선택
                                HoughModes mode = hcParams.Method == HoughCircleMethod.GradientAlt
                                    ? HoughModes.GradientAlt
                                    : HoughModes.Gradient;
                                double param2Val = hcParams.Method == HoughCircleMethod.GradientAlt
                                    ? hcParams.GradientAltPerfectness
                                    : hcParams.Param2;

                                int minR = hcParams.MinRadius;
                                int maxR = hcParams.MaxRadius;
                                if (maxR > 0 && minR > maxR)
                                {
                                    int tmp = minR;
                                    minR = maxR;
                                    maxR = tmp;
                                }

                                // 3. 허프 원 변환 (Cv2.HoughCircles) 수행
                                CircleSegment[] circles = Cv2.HoughCircles(
                                    blurred,
                                    mode,
                                    hcParams.Dp,
                                    hcParams.MinDist,
                                    hcParams.Param1,
                                    param2Val,
                                    minR,
                                    maxR);

                                // 4. 결과 컬러 영상에 검출된 원 외곽선, 중심점, 반지름 텍스트 렌더링
                                _destImage = new Mat();
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, _destImage, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(_destImage);

                                int circleThickness = Math.Max(2, _destImage.Cols / 350);
                                int centerRadius = Math.Max(2, _destImage.Cols / 220);

                                for (int i = 0; i < circles.Length; i++)
                                {
                                    CircleSegment c = circles[i];
                                    OpenCvSharp.Point center = new OpenCvSharp.Point(Math.Round(c.Center.X), Math.Round(c.Center.Y));
                                    int radius = (int)Math.Round(c.Radius);

                                    // 원 테두리 (초록색)
                                    Cv2.Circle(_destImage, center, radius, new Scalar(0, 255, 0), circleThickness, LineTypes.AntiAlias);

                                    if (hcParams.ShowCenterAndRadius)
                                    {
                                        // 중심점 (빨간색) 및 반지름 텍스트
                                        Cv2.Circle(_destImage, center, centerRadius, new Scalar(0, 0, 255), -1, LineTypes.AntiAlias);
                                        Cv2.PutText(
                                            _destImage,
                                            $"r:{radius}",
                                            new OpenCvSharp.Point(center.X - 14, center.Y - 6),
                                            HersheyFonts.HersheySimplex,
                                            0.4,
                                            new Scalar(255, 0, 0),
                                            1,
                                            LineTypes.AntiAlias);
                                    }
                                }

                                resultMessage += $": HoughCircles={circles.Length} (Mode={hcParams.Method}, Dp={hcParams.Dp:F1}, MinDist={hcParams.MinDist:F0}, R:{minR}~{maxR})";
                            }
                        }
                        break;

                    case "Distance Transform (Deep-Dive)":
                        if (parameters is DistanceTransformParams dtParams)
                        {
                            using (Mat gray = new Mat())
                            using (Mat bin = new Mat())
                            using (Mat dist = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    _srcImage.CopyTo(gray);
                                else
                                    Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);

                                ThresholdTypes tType = dtParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
                                Cv2.Threshold(gray, bin, dtParams.BinaryThreshold, 255, tType);

                                DistanceTypes distType = dtParams.Metric switch
                                {
                                    DistanceMetricType.L1_Manhattan => DistanceTypes.L1,
                                    DistanceMetricType.C_Chebyshev => DistanceTypes.C,
                                    _ => DistanceTypes.L2
                                };

                                // OpenCV 규격: L1 및 C 메트릭은 Mask3만 지원하며, Precise는 L2에서만 지원됨
                                DistanceTransformMasks maskType = dtParams.MaskSize switch
                                {
                                    DistanceMaskOption.Mask3 => DistanceTransformMasks.Mask3,
                                    DistanceMaskOption.Precise => distType == DistanceTypes.L2 ? DistanceTransformMasks.Precise : DistanceTransformMasks.Mask3,
                                    _ => distType == DistanceTypes.L2 ? DistanceTransformMasks.Mask5 : DistanceTransformMasks.Mask3
                                };

                                if (dtParams.OutputMode == DistanceOutputMode.VoronoiLabels)
                                {
                                    // 보로노이 다이어그램: 전경 객체(0)로부터 배경(255)까지의 최근접 객체 라벨(labels) 분할
                                    using (Mat invBin = new Mat())
                                    using (Mat labels = new Mat())
                                    {
                                        Cv2.BitwiseNot(bin, invBin);
                                        Cv2.DistanceTransformWithLabels(invBin, dist, labels, distType, maskType, DistanceTransformLabelTypes.CComp);

                                        Cv2.MinMaxLoc(labels, out _, out double maxLabel);
                                        int labelCount = Math.Max(1, (int)maxLabel);
                                        Vec3b[] palette = new Vec3b[labelCount + 1];
                                        Random rng = new Random(42);
                                        palette[0] = new Vec3b(20, 20, 20);
                                        for (int i = 1; i <= labelCount; i++)
                                            palette[i] = new Vec3b((byte)rng.Next(60, 240), (byte)rng.Next(60, 240), (byte)rng.Next(60, 240));

                                        _destImage = new Mat(bin.Size(), MatType.CV_8UC3);
                                        var lblIdx = labels.GetGenericIndexer<int>();
                                        var binIdx = bin.GetGenericIndexer<byte>();
                                        var dstIdx = _destImage.GetGenericIndexer<Vec3b>();

                                        for (int y = 0; y < bin.Rows; y++)
                                        {
                                            for (int x = 0; x < bin.Cols; x++)
                                            {
                                                if (binIdx[y, x] > 0)
                                                    dstIdx[y, x] = new Vec3b(255, 255, 255); // 원래 전경 객체는 흰색으로 강조
                                                else
                                                {
                                                    int lbl = Math.Clamp(lblIdx[y, x], 0, labelCount);
                                                    dstIdx[y, x] = palette[lbl];
                                                }
                                            }
                                        }
                                        resultMessage += $": Voronoi Diagram (Labels={labelCount}, Metric={dtParams.Metric})";
                                    }
                                }
                                else if (dtParams.OutputMode == DistanceOutputMode.MedialSkeleton)
                                {
                                    // 거리 변환 능선(Ridge / Local Maxima) 기반 중심 골격화(Medial Axis)
                                    Cv2.DistanceTransform(bin, dist, distType, maskType);
                                    using (Mat dilated = new Mat())
                                    using (Mat kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(3, 3)))
                                    {
                                        Cv2.Dilate(dist, dilated, kernel);
                                        _destImage = new Mat(bin.Size(), MatType.CV_8UC3, Scalar.All(0));
                                        var distIdx = dist.GetGenericIndexer<float>();
                                        var dilIdx = dilated.GetGenericIndexer<float>();
                                        var binIdx = bin.GetGenericIndexer<byte>();
                                        var dstIdx = _destImage.GetGenericIndexer<Vec3b>();

                                        int skelCount = 0;
                                        for (int y = 0; y < bin.Rows; y++)
                                        {
                                            for (int x = 0; x < bin.Cols; x++)
                                            {
                                                if (binIdx[y, x] > 0)
                                                {
                                                    float d = distIdx[y, x];
                                                    if (d > 1.5f && d >= dilIdx[y, x] - 0.15f)
                                                    {
                                                        dstIdx[y, x] = new Vec3b(0, 255, 255); // 노란색 중심 골격선
                                                        skelCount++;
                                                    }
                                                    else
                                                    {
                                                        dstIdx[y, x] = new Vec3b(65, 65, 65); // 반투명 객체 실루엣
                                                    }
                                                }
                                            }
                                        }
                                        resultMessage += $": Medial Skeleton Pixels={skelCount} (Metric={dtParams.Metric})";
                                    }
                                }
                                else
                                {
                                    // L1 / L2 / C 거리 맵 시각화 (등고선 강조 옵션 포함)
                                    Cv2.DistanceTransform(bin, dist, distType, maskType);
                                    Cv2.MinMaxLoc(dist, out _, out double maxDist);

                                    using (Mat dist8u = new Mat(dist.Size(), MatType.CV_8UC1))
                                    {
                                        var distIdx = dist.GetGenericIndexer<float>();
                                        var d8Idx = dist8u.GetGenericIndexer<byte>();
                                        double scale = maxDist > 0 ? 255.0 / maxDist : 1.0;

                                        for (int y = 0; y < dist.Rows; y++)
                                        {
                                            for (int x = 0; x < dist.Cols; x++)
                                            {
                                                float d = distIdx[y, x];
                                                if (d <= 0)
                                                {
                                                    d8Idx[y, x] = 0;
                                                }
                                                else if (dtParams.ContourStep > 0)
                                                {
                                                    // 등고선 계단화 + 경계 어둡게 처리하여 L1/L2/C 형태 차이 극대화
                                                    int band = (int)(d / dtParams.ContourStep);
                                                    bool isEdge = (d % dtParams.ContourStep) < 1.2f;
                                                    d8Idx[y, x] = isEdge ? (byte)20 : (byte)Math.Clamp(band * dtParams.ContourStep * scale + 35, 30, 255);
                                                }
                                                else
                                                {
                                                    d8Idx[y, x] = (byte)Math.Clamp(d * scale, 0, 255);
                                                }
                                            }
                                        }

                                        _destImage = new Mat();
                                        Cv2.ApplyColorMap(dist8u, _destImage, ColormapTypes.Jet);
                                    }
                                    resultMessage += $": DistanceMap (Metric={dtParams.Metric}, Mask={maskType}, MaxDist={maxDist:F1}px)";
                                }
                            }
                        }
                        break;

                    case "Connected Components (Deep-Dive)":
                        if (parameters is ConnectedComponentsDeepParams cclParams)
                        {
                            using (Mat gray = new Mat())
                            using (Mat bin = new Mat())
                            using (Mat labels = new Mat())
                            using (Mat stats = new Mat())
                            using (Mat centroids = new Mat())
                            {
                                if (_srcImage.Channels() == 3)
                                    Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);
                                else
                                    _srcImage.CopyTo(gray);

                                ThresholdTypes thType = cclParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
                                Cv2.Threshold(gray, bin, cclParams.ThresholdValue, 255, thType);

                                PixelConnectivity conn = cclParams.Connectivity;
                                ConnectedComponentsAlgorithmsTypes algoType = cclParams.Algorithm switch
                                {
                                    CclAlgorithmOption.BBDT_Grana => ConnectedComponentsAlgorithmsTypes.GRANA,
                                    CclAlgorithmOption.Spaghetti_Bolelli => ConnectedComponentsAlgorithmsTypes.BOLELLI,
                                    CclAlgorithmOption.SAUF_Wu => ConnectedComponentsAlgorithmsTypes.WU,
                                    _ => ConnectedComponentsAlgorithmsTypes.Default
                                };

                                var sw = System.Diagnostics.Stopwatch.StartNew();
                                int numLabels = Cv2.ConnectedComponentsWithStatsWithAlgorithm(bin, labels, stats, centroids, conn, MatType.CV_32S, algoType);
                                sw.Stop();

                                _destImage = new Mat();
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, _destImage, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(_destImage);

                                // 배경을 약간 어둡게 눌러 선별된 블롭을 강조
                                Cv2.ConvertScaleAbs(_destImage, _destImage, 0.45, 0);

                                Vec3b[] palette =
                                {
                                    new Vec3b(60, 220, 60),
                                    new Vec3b(255, 170, 40),
                                    new Vec3b(60, 210, 255),
                                    new Vec3b(220, 90, 255),
                                    new Vec3b(90, 120, 255),
                                    new Vec3b(180, 255, 80)
                                };

                                var labelIdx = labels.GetGenericIndexer<int>();
                                var dstIdx = _destImage.GetGenericIndexer<Vec3b>();

                                bool[] passed = new bool[numLabels];
                                double[] arArr = new double[numLabels];
                                double[] extArr = new double[numLabels];
                                double[] circArr = new double[numLabels];

                                int totalCandidates = 0;
                                int passedCount = 0;

                                for (int i = 1; i < numLabels; i++)
                                {
                                    int area = stats.At<int>(i, (int)ConnectedComponentsTypes.Area);
                                    if (area < cclParams.MinArea) continue;
                                    totalCandidates++;

                                    int x = stats.At<int>(i, (int)ConnectedComponentsTypes.Left);
                                    int y = stats.At<int>(i, (int)ConnectedComponentsTypes.Top);
                                    int w = stats.At<int>(i, (int)ConnectedComponentsTypes.Width);
                                    int h = stats.At<int>(i, (int)ConnectedComponentsTypes.Height);

                                    double aspectRatio = (double)w / Math.Max(1, h);
                                    double extent = (double)area / Math.Max(1, w * h);

                                    // 개별 라벨 영역의 외곽선 둘레로 원형도(Circularity = 4πA/P²) 계산
                                    double circularity = 0.0;
                                    using (Mat singleMask = new Mat())
                                    {
                                        Cv2.Compare(labels, new Scalar(i), singleMask, CmpType.EQ);
                                        Cv2.FindContours(singleMask, out OpenCvSharp.Point[][] cnts, out _, RetrievalModes.External, ContourApproximationModes.ApproxNone);
                                        if (cnts.Length > 0)
                                        {
                                            double peri = Cv2.ArcLength(cnts[0], true);
                                            if (peri > 0) circularity = Math.Min(1.0, (4.0 * Math.PI * area) / (peri * peri));
                                        }
                                    }

                                    arArr[i] = aspectRatio;
                                    extArr[i] = extent;
                                    circArr[i] = circularity;

                                    if (extent >= cclParams.MinExtent &&
                                        aspectRatio >= cclParams.MinAspectRatio &&
                                        aspectRatio <= cclParams.MaxAspectRatio)
                                    {
                                        passed[i] = true;
                                        passedCount++;
                                    }
                                }

                                // 통과한 블롭만 선명한 팔레트 색상으로 렌더링
                                for (int r = 0; r < labels.Rows; r++)
                                {
                                    for (int c = 0; c < labels.Cols; c++)
                                    {
                                        int lbl = labelIdx[r, c];
                                        if (lbl > 0 && passed[lbl])
                                        {
                                            dstIdx[r, c] = palette[(lbl - 1) % palette.Length];
                                        }
                                    }
                                }

                                // 형상 특징량 오버레이 (Bounding Box, Centroid, AR/Ex/Circ)
                                if (cclParams.ShowDescriptors)
                                {
                                    for (int i = 1; i < numLabels; i++)
                                    {
                                        if (!passed[i]) continue;
                                        int x = stats.At<int>(i, (int)ConnectedComponentsTypes.Left);
                                        int y = stats.At<int>(i, (int)ConnectedComponentsTypes.Top);
                                        int w = stats.At<int>(i, (int)ConnectedComponentsTypes.Width);
                                        int h = stats.At<int>(i, (int)ConnectedComponentsTypes.Height);
                                        double cx = centroids.At<double>(i, 0);
                                        double cy = centroids.At<double>(i, 1);

                                        Cv2.Rectangle(_destImage, new OpenCvSharp.Rect(x, y, w, h), new Scalar(0, 255, 255), 2);
                                        Cv2.Circle(_destImage, new OpenCvSharp.Point((int)cx, (int)cy), 4, new Scalar(0, 0, 255), -1);
                                        string labelText = $"#{i} AR:{arArr[i]:F2} Ex:{extArr[i]:F2}";
                                        int textY = Math.Max(16, y - 5);
                                        Cv2.PutText(_destImage, labelText, new OpenCvSharp.Point(x, textY),
                                            HersheyFonts.HersheySimplex, 0.42, new Scalar(255, 255, 255), 1, LineTypes.AntiAlias);
                                    }
                                }

                                resultMessage += $": CCL ({cclParams.Algorithm}, {conn}, {sw.Elapsed.TotalMilliseconds:F2}ms) Passed={passedCount}/{totalCandidates}";
                            }
                        }
                        break;

                    case "Flood Fill Segmentation":
                        if (parameters is FloodFillParams ffParams)
                        {
                            using (Mat workImg = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, workImg, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(workImg);

                                int seedX = Math.Clamp((int)(workImg.Cols * ffParams.SeedXPercent / 100.0), 0, workImg.Cols - 1);
                                int seedY = Math.Clamp((int)(workImg.Rows * ffParams.SeedYPercent / 100.0), 0, workImg.Rows - 1);
                                OpenCvSharp.Point seedPt = new OpenCvSharp.Point(seedX, seedY);

                                // FloodFill 마스크는 원본보다 가로/세로 각각 2픽셀씩 커야 함 (rows+2, cols+2)
                                using (Mat mask = new Mat(workImg.Rows + 2, workImg.Cols + 2, MatType.CV_8UC1, Scalar.All(0)))
                                {
                                    FloodFillFlags flags = (ffParams.Connectivity == PixelConnectivity.Connectivity8)
                                        ? FloodFillFlags.Link8
                                        : FloodFillFlags.Link4;

                                    if (ffParams.RangeMode == FloodFillRangeMode.FixedRange)
                                        flags |= FloodFillFlags.FixedRange;

                                    // 마스크에 기록할 값(255)을 상위 비트(8..15)에 인코딩
                                    flags |= (FloodFillFlags)(255 << 8);

                                    if (ffParams.OutputMode == FloodFillOutputMode.MaskOnlyBinary)
                                        flags |= FloodFillFlags.MaskOnly;

                                    Scalar loDiff = Scalar.All(ffParams.LoDiff);
                                    Scalar upDiff = Scalar.All(ffParams.UpDiff);
                                    Scalar newVal = new Scalar(40, 210, 255); // 선명한 주황/금색 계열 채우기

                                    int filledPixels = Cv2.FloodFill(
                                        workImg,
                                        mask,
                                        seedPt,
                                        newVal,
                                        out OpenCvSharp.Rect filledRect,
                                        loDiff,
                                        upDiff,
                                        flags);

                                    if (ffParams.OutputMode == FloodFillOutputMode.MaskOnlyBinary)
                                    {
                                        // (rows+2, cols+2) 마스크에서 테두리 1px을 제외한 내부 영역만 추출
                                        using (Mat croppedMask = new Mat(mask, new OpenCvSharp.Rect(1, 1, workImg.Cols, workImg.Rows)))
                                        {
                                            _destImage = new Mat();
                                            Cv2.CvtColor(croppedMask, _destImage, ColorConversionCodes.GRAY2BGR);
                                        }
                                    }
                                    else
                                    {
                                        _destImage = workImg.Clone();
                                    }

                                    if (ffParams.ShowSeedMarker)
                                    {
                                        Cv2.Rectangle(_destImage, filledRect, new Scalar(0, 255, 0), 2);
                                        Cv2.DrawMarker(_destImage, seedPt, new Scalar(0, 0, 255), MarkerTypes.Cross, 18, 2);
                                        Cv2.Circle(_destImage, seedPt, 5, new Scalar(255, 255, 255), 2);
                                    }

                                    double ratio = 100.0 * filledPixels / Math.Max(1, workImg.Rows * workImg.Cols);
                                    resultMessage += $": FloodFill ({ffParams.RangeMode}, {ffParams.OutputMode}, tol={ffParams.LoDiff}/{ffParams.UpDiff}) Filled={filledPixels}px ({ratio:F1}%)";
                                }
                            }
                        }
                        break;

                    case "Watershed (Deep-Dive)":
                        if (parameters is WatershedDeepParams wsParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat gray = new Mat())
                            using (Mat bin = new Mat())
                            using (Mat opening = new Mat())
                            using (Mat sureBg = new Mat())
                            using (Mat dist = new Mat())
                            using (Mat sureFg = new Mat())
                            using (Mat sureFg8u = new Mat())
                            using (Mat unknown = new Mat())
                            using (Mat markers = new Mat())
                            using (Mat gradBgr = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);

                                // 1. Otsu 자동 이진화
                                ThresholdTypes thType = (wsParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary) | ThresholdTypes.Otsu;
                                Cv2.Threshold(gray, bin, 0, 255, thType);

                                using (Mat kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new OpenCvSharp.Size(wsParams.MorphKernelSize, wsParams.MorphKernelSize)))
                                {
                                    // 2. 모폴로지 열림(Opening)으로 미세 노이즈 제거 + Sure BG 팽창
                                    Cv2.MorphologyEx(bin, opening, MorphTypes.Open, kernel, iterations: wsParams.OpeningIterations);
                                    Cv2.Dilate(opening, sureBg, kernel, iterations: wsParams.BgDilationIterations);

                                    // 3. 모폴로지 그라디언트(MorphTypes.Gradient) 지형도 생성 (경계 능선 강화)
                                    Cv2.MorphologyEx(srcBgr, gradBgr, MorphTypes.Gradient, kernel);
                                }

                                // 4. 거리 변환 -> Sure FG 씨앗 마커 추출
                                Cv2.DistanceTransform(opening, dist, DistanceTypes.L2, DistanceTransformMasks.Mask5);
                                Cv2.MinMaxLoc(dist, out _, out double maxDist);
                                Cv2.Threshold(dist, sureFg, wsParams.FgDistRatio * maxDist, 255, ThresholdTypes.Binary);
                                sureFg.ConvertTo(sureFg8u, MatType.CV_8UC1);

                                // 5. Unknown 경계 영역 = Sure BG - Sure FG
                                Cv2.Subtract(sureBg, sureFg8u, unknown);

                                // 6. 마커 라벨링 (배경=1, Unknown=0, 개별 객체 시드=2..N+1)
                                int numSeeds = Cv2.ConnectedComponents(sureFg8u, markers);
                                Cv2.Add(markers, new Scalar(1), markers);
                                markers.SetTo(new Scalar(0), unknown);

                                int objCount = Math.Max(0, numSeeds - 1);

                                Vec3b[] palette =
                                {
                                    new Vec3b(80, 220, 80),
                                    new Vec3b(255, 160, 50),
                                    new Vec3b(60, 210, 255),
                                    new Vec3b(230, 90, 240),
                                    new Vec3b(90, 110, 255),
                                    new Vec3b(170, 255, 90),
                                    new Vec3b(255, 120, 170),
                                    new Vec3b(80, 255, 210)
                                };

                                if (wsParams.DisplayStage == WatershedDeepStage.MorphGradientMap)
                                {
                                    _destImage = new Mat();
                                    Cv2.ConvertScaleAbs(gradBgr, _destImage, 2.2, 0);
                                    resultMessage += $": MorphGradient Elevation Map (Kernel={wsParams.MorphKernelSize}x{wsParams.MorphKernelSize})";
                                }
                                else if (wsParams.DisplayStage == WatershedDeepStage.MarkerSeeds)
                                {
                                    _destImage = new Mat(srcBgr.Size(), MatType.CV_8UC3, new Scalar(35, 35, 35));
                                    var mIdx = markers.GetGenericIndexer<int>();
                                    var dIdx = _destImage.GetGenericIndexer<Vec3b>();
                                    for (int y = 0; y < markers.Rows; y++)
                                    {
                                        for (int x = 0; x < markers.Cols; x++)
                                        {
                                            int m = mIdx[y, x];
                                            if (m == 0) dIdx[y, x] = new Vec3b(110, 110, 110);      // Unknown 영역
                                            else if (m >= 2) dIdx[y, x] = palette[(m - 2) % palette.Length]; // 전경 시드
                                        }
                                    }
                                    resultMessage += $": Marker Seeds (FgRatio={wsParams.FgDistRatio:F2}) Seeds={objCount}";
                                }
                                else
                                {
                                    // 7. Watershed 실행 (모폴로지 그라디언트 지형도 또는 원본 컬러 영상)
                                    using (Mat topoInput = wsParams.UseMorphGradient ? gradBgr.Clone() : srcBgr.Clone())
                                    {
                                        Cv2.Watershed(topoInput, markers);
                                    }

                                    using (Mat colorOverlay = srcBgr.Clone())
                                    {
                                        var mIdx = markers.GetGenericIndexer<int>();
                                        var oIdx = colorOverlay.GetGenericIndexer<Vec3b>();

                                        long[] sumX = new long[numSeeds + 2];
                                        long[] sumY = new long[numSeeds + 2];
                                        int[] cnt = new int[numSeeds + 2];

                                        for (int y = 0; y < markers.Rows; y++)
                                        {
                                            for (int x = 0; x < markers.Cols; x++)
                                            {
                                                int m = mIdx[y, x];
                                                if (m >= 2 && m < sumX.Length)
                                                {
                                                    oIdx[y, x] = palette[(m - 2) % palette.Length];
                                                    sumX[m] += x;
                                                    sumY[m] += y;
                                                    cnt[m]++;
                                                }
                                            }
                                        }

                                        _destImage = new Mat();
                                        Cv2.AddWeighted(srcBgr, 0.58, colorOverlay, 0.42, 0, _destImage);

                                        // 분수령 댐 경계선(-1)을 선명한 빨간색으로 강조
                                        var dstIdx = _destImage.GetGenericIndexer<Vec3b>();
                                        for (int y = 1; y < markers.Rows - 1; y++)
                                        {
                                            for (int x = 1; x < markers.Cols - 1; x++)
                                            {
                                                if (mIdx[y, x] == -1)
                                                    dstIdx[y, x] = new Vec3b(0, 0, 255);
                                            }
                                        }

                                        int counted = 0;
                                        for (int m = 2; m < sumX.Length; m++)
                                        {
                                            if (cnt[m] < 20) continue;
                                            counted++;
                                            if (wsParams.ShowObjectIndex)
                                            {
                                                int cx = (int)(sumX[m] / cnt[m]);
                                                int cy = (int)(sumY[m] / cnt[m]);
                                                Cv2.Circle(_destImage, new OpenCvSharp.Point(cx, cy), 9, new Scalar(20, 20, 20), -1);
                                                string numText = counted.ToString();
                                                int tx = cx - (numText.Length > 1 ? 7 : 4);
                                                Cv2.PutText(_destImage, numText, new OpenCvSharp.Point(tx, cy + 4),
                                                    HersheyFonts.HersheySimplex, 0.38, new Scalar(255, 255, 255), 1, LineTypes.AntiAlias);
                                            }
                                        }

                                        resultMessage += $": Watershed Deep-Dive (MorphGrad={wsParams.UseMorphGradient}, FgRatio={wsParams.FgDistRatio:F2}) Counted={counted} objects";
                                    }
                                }
                            }
                        }
                        break;

                    case "GrabCut (Deep-Dive)":
                        if (parameters is GrabCutDeepParams gcParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat mask = new Mat())
                            using (Mat bgdModel = new Mat())
                            using (Mat fgdModel = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                int rx = Math.Clamp((int)(srcBgr.Cols * gcParams.RoiXPercent / 100.0), 1, srcBgr.Cols - 10);
                                int ry = Math.Clamp((int)(srcBgr.Rows * gcParams.RoiYPercent / 100.0), 1, srcBgr.Rows - 10);
                                int rw = Math.Clamp((int)(srcBgr.Cols * gcParams.RoiWPercent / 100.0), 10, srcBgr.Cols - rx - 1);
                                int rh = Math.Clamp((int)(srcBgr.Rows * gcParams.RoiHPercent / 100.0), 10, srcBgr.Rows - ry - 1);
                                OpenCvSharp.Rect roiRect = new OpenCvSharp.Rect(rx, ry, rw, rh);

                                // 1단계: 사각형 ROI 기반 GMM 초기화 및 1차 Min-Cut 분할
                                Cv2.GrabCut(srcBgr, mask, roiRect, bgdModel, fgdModel, gcParams.RectIterations, GrabCutModes.InitWithRect);

                                OpenCvSharp.Point fgPt = new OpenCvSharp.Point(
                                    Math.Clamp((int)(srcBgr.Cols * gcParams.FgSeedXPercent / 100.0), 0, srcBgr.Cols - 1),
                                    Math.Clamp((int)(srcBgr.Rows * gcParams.FgSeedYPercent / 100.0), 0, srcBgr.Rows - 1));
                                OpenCvSharp.Point bgPt = new OpenCvSharp.Point(
                                    Math.Clamp((int)(srcBgr.Cols * gcParams.BgSeedXPercent / 100.0), 0, srcBgr.Cols - 1),
                                    Math.Clamp((int)(srcBgr.Rows * gcParams.BgSeedYPercent / 100.0), 0, srcBgr.Rows - 1));

                                if (gcParams.DisplayStage != GrabCutDeepStage.Stage1_RectOnly)
                                {
                                    // 2단계: 사용자 확실한 전경(GC_FGD=1) 및 배경(GC_BGD=0) 마스크 주입 후 재학습/보정
                                    Cv2.Circle(mask, fgPt, gcParams.SeedRadius, new Scalar((byte)GrabCutClasses.FGD), -1);
                                    Cv2.Circle(mask, bgPt, gcParams.SeedRadius, new Scalar((byte)GrabCutClasses.BGD), -1);

                                    Cv2.GrabCut(srcBgr, mask, roiRect, bgdModel, fgdModel, gcParams.MaskIterations, GrabCutModes.InitWithMask);
                                }

                                int fgPixels = 0;
                                var maskIdx = mask.GetGenericIndexer<byte>();

                                if (gcParams.DisplayStage == GrabCutDeepStage.Stage2_FourClassMask)
                                {
                                    _destImage = new Mat(srcBgr.Size(), MatType.CV_8UC3);
                                    var dstIdx = _destImage.GetGenericIndexer<Vec3b>();
                                    for (int y = 0; y < mask.Rows; y++)
                                    {
                                        for (int x = 0; x < mask.Cols; x++)
                                        {
                                            byte c = maskIdx[y, x];
                                            if (c == (byte)GrabCutClasses.FGD) { dstIdx[y, x] = new Vec3b(60, 230, 80); fgPixels++; }
                                            else if (c == (byte)GrabCutClasses.PR_FGD) { dstIdx[y, x] = new Vec3b(40, 180, 255); fgPixels++; }
                                            else if (c == (byte)GrabCutClasses.PR_BGD) { dstIdx[y, x] = new Vec3b(95, 65, 45); }
                                            else { dstIdx[y, x] = new Vec3b(30, 20, 20); }
                                        }
                                    }
                                }
                                else
                                {
                                    _destImage = new Mat(srcBgr.Size(), MatType.CV_8UC3, new Scalar(24, 24, 28));
                                    var srcIdx = srcBgr.GetGenericIndexer<Vec3b>();
                                    var dstIdx = _destImage.GetGenericIndexer<Vec3b>();
                                    for (int y = 0; y < mask.Rows; y++)
                                    {
                                        for (int x = 0; x < mask.Cols; x++)
                                        {
                                            byte c = maskIdx[y, x];
                                            if (c == (byte)GrabCutClasses.FGD || c == (byte)GrabCutClasses.PR_FGD)
                                            {
                                                dstIdx[y, x] = srcIdx[y, x];
                                                fgPixels++;
                                            }
                                        }
                                    }
                                }

                                if (gcParams.ShowGuides)
                                {
                                    Cv2.Rectangle(_destImage, roiRect, new Scalar(0, 255, 255), 2);
                                    if (gcParams.DisplayStage != GrabCutDeepStage.Stage1_RectOnly)
                                    {
                                        Cv2.Circle(_destImage, fgPt, gcParams.SeedRadius, new Scalar(0, 255, 0), 2);
                                        Cv2.Circle(_destImage, bgPt, gcParams.SeedRadius, new Scalar(0, 0, 255), 2);
                                    }
                                }

                                double fgRatio = 100.0 * fgPixels / Math.Max(1, srcBgr.Rows * srcBgr.Cols);
                                resultMessage += $": GrabCut ({gcParams.DisplayStage}) FG={fgPixels}px ({fgRatio:F1}%)";
                            }
                        }
                        break;

                    case "Mean Shift Filtering":
                        if (parameters is MeanShiftParams msParams)
                        {
                            using (Mat srcBgr = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                _destImage = new Mat();
                                var termCrit = new TermCriteria(CriteriaTypes.MaxIter | CriteriaTypes.Eps, 5, 1.0);
                                var sw = System.Diagnostics.Stopwatch.StartNew();
                                Cv2.PyrMeanShiftFiltering(srcBgr, _destImage, msParams.SpatialRadius, msParams.ColorRadius, msParams.MaxLevel, termCrit);
                                sw.Stop();

                                if (msParams.ShowSegmentEdges)
                                {
                                    using (Mat gray = new Mat())
                                    using (Mat edges = new Mat())
                                    {
                                        Cv2.CvtColor(_destImage, gray, ColorConversionCodes.BGR2GRAY);
                                        Cv2.Canny(gray, edges, 35, 100);
                                        _destImage.SetTo(new Scalar(255, 255, 0), edges); // 시안(하늘색) 분할 경계선 오버레이
                                    }
                                }

                                resultMessage += $": MeanShift (sp={msParams.SpatialRadius:F0}, sr={msParams.ColorRadius:F0}, lvl={msParams.MaxLevel}, {sw.Elapsed.TotalMilliseconds:F1}ms)";
                            }
                        }
                        break;

                    case "Image Moments & Orientation":
                        if (parameters is ImageMomentsParams momParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat gray = new Mat())
                            using (Mat bin = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);

                                ThresholdTypes thType = momParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
                                if (momParams.UseOtsu)
                                {
                                    thType |= ThresholdTypes.Otsu;
                                    Cv2.Threshold(gray, bin, 0, 255, thType);
                                }
                                else
                                {
                                    Cv2.Threshold(gray, bin, momParams.ThresholdValue, 255, thType);
                                }

                                // 외곽선 검출 (테두리 내부의 개별 부품도 놓치지 않도록 List 사용)
                                Cv2.FindContours(bin, out OpenCvSharp.Point[][] contours, out _, RetrievalModes.List, ContourApproximationModes.ApproxSimple);

                                _destImage = srcBgr.Clone();
                                int validCount = 0;

                                foreach (var cnt in contours)
                                {
                                    Moments m = Cv2.Moments(cnt);
                                    if (m.M00 < momParams.MinArea || m.M00 > momParams.MaxArea) continue;
                                    validCount++;

                                    // 1. 0차/1차 공간 모멘트로 무게중심(Centroid) 계산
                                    double cx = m.M10 / m.M00;
                                    double cy = m.M01 / m.M00;
                                    var center = new OpenCvSharp.Point((int)Math.Round(cx), (int)Math.Round(cy));

                                    // 2. 2차 중심 모멘트(mu20, mu02, mu11)로 주축 회전 각도(Principal Axis Angle) 계산
                                    double thetaRad = 0.5 * Math.Atan2(2.0 * m.Mu11, m.Mu20 - m.Mu02);
                                    double thetaDeg = thetaRad * 180.0 / Math.PI;

                                    // 3. 공분산 행렬 고유값으로 이심률(Eccentricity: 0=원형, 1=직선형) 계산
                                    double a = m.Mu20 / m.M00;
                                    double b = m.Mu11 / m.M00;
                                    double c = m.Mu02 / m.M00;
                                    double disc = Math.Sqrt(Math.Max(0.0, (a - c) * (a - c) + 4.0 * b * b));
                                    double lambda1 = 0.5 * (a + c + disc);
                                    double lambda2 = Math.Max(0.0, 0.5 * (a + c - disc));
                                    double eccentricity = lambda1 > 1e-6 ? Math.Sqrt(Math.Max(0.0, 1.0 - lambda2 / lambda1)) : 0.0;

                                    // 외곽선 강조
                                    Cv2.DrawContours(_destImage, new[] { cnt }, -1, new Scalar(255, 220, 0), 2);

                                    if (momParams.ShowPrincipalAxes)
                                    {
                                        double majorLen = momParams.AxisLength;
                                        double minorLen = momParams.AxisLength * 0.45;

                                        // 주축 (Major Axis, 초록색 화살표)
                                        var majorEnd = new OpenCvSharp.Point(
                                            (int)Math.Round(cx + majorLen * Math.Cos(thetaRad)),
                                            (int)Math.Round(cy + majorLen * Math.Sin(thetaRad)));
                                        var majorBack = new OpenCvSharp.Point(
                                            (int)Math.Round(cx - majorLen * 0.6 * Math.Cos(thetaRad)),
                                            (int)Math.Round(cy - majorLen * 0.6 * Math.Sin(thetaRad)));
                                        Cv2.Line(_destImage, majorBack, center, new Scalar(0, 220, 0), 2, LineTypes.AntiAlias);
                                        Cv2.ArrowedLine(_destImage, center, majorEnd, new Scalar(0, 255, 0), 3, LineTypes.AntiAlias, tipLength: 0.16);

                                        // 단축 (Minor Axis, 주황색 화살표, 주축과 90도 직교)
                                        double minorRad = thetaRad + Math.PI / 2.0;
                                        var minorEnd = new OpenCvSharp.Point(
                                            (int)Math.Round(cx + minorLen * Math.Cos(minorRad)),
                                            (int)Math.Round(cy + minorLen * Math.Sin(minorRad)));
                                        Cv2.ArrowedLine(_destImage, center, minorEnd, new Scalar(0, 165, 255), 2, LineTypes.AntiAlias, tipLength: 0.22);
                                    }

                                    // 무게중심 점 표시 (빨간색 + 흰 테두리)
                                    Cv2.Circle(_destImage, center, 5, new Scalar(0, 0, 255), -1);
                                    Cv2.Circle(_destImage, center, 6, new Scalar(255, 255, 255), 1);

                                    if (momParams.ShowMomentInfo)
                                    {
                                        string info = $"#{validCount} {thetaDeg:F1}deg (Ecc:{eccentricity:F2})";
                                        var textPt = new OpenCvSharp.Point(Math.Max(8, center.X - 60), Math.Max(22, center.Y - 14));
                                        Cv2.PutText(_destImage, info, new OpenCvSharp.Point(textPt.X + 1, textPt.Y + 1),
                                            HersheyFonts.HersheySimplex, 0.50, new Scalar(0, 0, 0), 2, LineTypes.AntiAlias);
                                        Cv2.PutText(_destImage, info, textPt,
                                            HersheyFonts.HersheySimplex, 0.50, new Scalar(0, 255, 255), 1, LineTypes.AntiAlias);
                                    }
                                }

                                resultMessage += $": Image Moments Analyzed={validCount} objects (Otsu={momParams.UseOtsu}, Area={momParams.MinArea}~{momParams.MaxArea})";
                            }
                        }
                        break;

                    case "Bounding Shapes & Fitting":
                        if (parameters is BoundingShapesParams bsParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat gray = new Mat())
                            using (Mat bin = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);
                                ThresholdTypes thType = bsParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
                                Cv2.Threshold(gray, bin, bsParams.ThresholdValue, 255, thType);

                                Cv2.FindContours(bin, out OpenCvSharp.Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

                                _destImage = srcBgr.Clone();
                                int count = 0;

                                foreach (var cnt in contours)
                                {
                                    double area = Cv2.ContourArea(cnt);
                                    if (area < bsParams.MinArea) continue;
                                    count++;

                                    var axisRect = Cv2.BoundingRect(cnt);
                                    var minRect = Cv2.MinAreaRect(cnt);

                                    if (bsParams.ShapeMode == BoundingShapeMode.MinAreaRectVsAxisRect ||
                                        bsParams.ShapeMode == BoundingShapeMode.AllCombined)
                                    {
                                        // 1. 일반 축 정렬 사각형 (빨간색 얇은 선)
                                        Cv2.Rectangle(_destImage, axisRect, new Scalar(0, 0, 220), 1);

                                        // 2. 회전 최소 외접 사각형 (초록색 굵은 선)
                                        Point2f[] boxPts = minRect.Points();
                                        OpenCvSharp.Point[] polyPts = boxPts.Select(p => new OpenCvSharp.Point((int)Math.Round(p.X), (int)Math.Round(p.Y))).ToArray();
                                        Cv2.Polylines(_destImage, new[] { polyPts }, true, new Scalar(0, 190, 0), 2, LineTypes.AntiAlias);

                                        if (bsParams.ShowMeasurements && bsParams.ShapeMode == BoundingShapeMode.MinAreaRectVsAxisRect)
                                        {
                                            string txt = $"#{count} {minRect.Size.Width:F0}x{minRect.Size.Height:F0} ({minRect.Angle:F1}deg)";
                                            Cv2.PutText(_destImage, txt, new OpenCvSharp.Point(axisRect.X, Math.Max(16, axisRect.Y - 4)),
                                                HersheyFonts.HersheySimplex, 0.42, new Scalar(0, 120, 0), 1, LineTypes.AntiAlias);
                                        }
                                    }

                                    if (bsParams.ShapeMode == BoundingShapeMode.CircleAndTriangle ||
                                        bsParams.ShapeMode == BoundingShapeMode.AllCombined)
                                    {
                                        // 3. 최소 외접원 (파란/시안)
                                        Cv2.MinEnclosingCircle(cnt, out Point2f cCenter, out float cRadius);
                                        Cv2.Circle(_destImage, (int)Math.Round(cCenter.X), (int)Math.Round(cCenter.Y), (int)Math.Round(cRadius),
                                            new Scalar(220, 130, 0), 2, LineTypes.AntiAlias);

                                        // 4. 최소 외접 삼각형 (주황)
                                        Cv2.MinEnclosingTriangle(cnt, out Point2f[] triPts);
                                        if (triPts != null && triPts.Length == 3)
                                        {
                                            OpenCvSharp.Point[] triInt = triPts.Select(p => new OpenCvSharp.Point((int)Math.Round(p.X), (int)Math.Round(p.Y))).ToArray();
                                            Cv2.Polylines(_destImage, new[] { triInt }, true, new Scalar(0, 140, 255), 2, LineTypes.AntiAlias);
                                        }

                                        if (bsParams.ShowMeasurements && bsParams.ShapeMode == BoundingShapeMode.CircleAndTriangle)
                                        {
                                            string txt = $"#{count} R:{cRadius:F1}px";
                                            Cv2.PutText(_destImage, txt, new OpenCvSharp.Point((int)cCenter.X - 32, (int)cCenter.Y + 4),
                                                HersheyFonts.HersheySimplex, 0.45, new Scalar(180, 70, 0), 1, LineTypes.AntiAlias);
                                        }
                                    }

                                    if (bsParams.ShapeMode == BoundingShapeMode.FitEllipseAndLine ||
                                        bsParams.ShapeMode == BoundingShapeMode.AllCombined)
                                    {
                                        // 5. 최소자승 타원 피팅 (마젠타, 점 5개 이상 필수)
                                        if (cnt.Length >= 5)
                                        {
                                            RotatedRect ell = Cv2.FitEllipse(cnt);
                                            Cv2.Ellipse(_destImage, ell, new Scalar(220, 0, 200), 2, LineTypes.AntiAlias);
                                        }

                                        // 6. 중심 직선 피팅 (FitLine, 파란색 직선)
                                        Line2D line = Cv2.FitLine(cnt, DistanceTypes.L2, 0, 0.01, 0.01);
                                        double halfSpan = Math.Max(axisRect.Width, axisRect.Height) * 0.55;
                                        var p1 = new OpenCvSharp.Point((int)Math.Round(line.X1 - line.Vx * halfSpan), (int)Math.Round(line.Y1 - line.Vy * halfSpan));
                                        var p2 = new OpenCvSharp.Point((int)Math.Round(line.X1 + line.Vx * halfSpan), (int)Math.Round(line.Y1 + line.Vy * halfSpan));
                                        Cv2.Line(_destImage, p1, p2, new Scalar(255, 80, 0), 2, LineTypes.AntiAlias);

                                        if (bsParams.ShowMeasurements && bsParams.ShapeMode == BoundingShapeMode.FitEllipseAndLine)
                                        {
                                            double lineAngle = Math.Atan2(line.Vy, line.Vx) * 180.0 / Math.PI;
                                            string txt = $"#{count} Line:{lineAngle:F1}deg";
                                            Cv2.PutText(_destImage, txt, new OpenCvSharp.Point((int)line.X1 - 45, (int)line.Y1 - 6),
                                                HersheyFonts.HersheySimplex, 0.42, new Scalar(180, 0, 160), 1, LineTypes.AntiAlias);
                                        }
                                    }
                                }

                                resultMessage += $": Bounding Shapes ({bsParams.ShapeMode}) Analyzed={count} objects";
                            }
                        }
                        break;

                    case "Polygon & Convexity Defects":
                        if (parameters is PolygonConvexityParams pcParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat gray = new Mat())
                            using (Mat bin = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);
                                ThresholdTypes thType = pcParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
                                Cv2.Threshold(gray, bin, pcParams.ThresholdValue, 255, thType);

                                Cv2.FindContours(bin, out OpenCvSharp.Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

                                _destImage = srcBgr.Clone();
                                int objCount = 0;
                                int totalDefects = 0;

                                foreach (var cnt in contours)
                                {
                                    double area = Cv2.ContourArea(cnt);
                                    if (area < pcParams.MinArea) continue;
                                    objCount++;

                                    var rect = Cv2.BoundingRect(cnt);
                                    double peri = Cv2.ArcLength(cnt, true);
                                    OpenCvSharp.Point[] approx = Cv2.ApproxPolyDP(cnt, pcParams.EpsilonRatio * peri, true);
                                    bool isConvex = Cv2.IsContourConvex(approx);

                                    string shapeName;
                                    if (!isConvex)
                                    {
                                        shapeName = $"Concave({approx.Length}v)";
                                    }
                                    else if (approx.Length == 3) shapeName = "Triangle";
                                    else if (approx.Length == 4)
                                    {
                                        double ar = (double)rect.Width / Math.Max(1, rect.Height);
                                        shapeName = (ar >= 0.88 && ar <= 1.12) ? "Square" : "Rectangle";
                                    }
                                    else if (approx.Length == 5) shapeName = "Pentagon";
                                    else if (approx.Length == 6) shapeName = "Hexagon";
                                    else shapeName = "Circle";

                                    if (pcParams.Mode == PolygonConvexityMode.PolygonClassification ||
                                        pcParams.Mode == PolygonConvexityMode.CombinedAll)
                                    {
                                        Cv2.Polylines(_destImage, new[] { approx }, true, new Scalar(0, 190, 0), 2, LineTypes.AntiAlias);
                                        foreach (var pt in approx)
                                            Cv2.Circle(_destImage, pt, 4, new Scalar(255, 80, 0), -1);

                                        Cv2.PutText(_destImage, shapeName, new OpenCvSharp.Point(rect.X, Math.Max(16, rect.Y - 6)),
                                            HersheyFonts.HersheySimplex, 0.48, new Scalar(0, 130, 0), 2, LineTypes.AntiAlias);
                                    }

                                    if (pcParams.Mode == PolygonConvexityMode.ConvexHullAndDefects ||
                                        pcParams.Mode == PolygonConvexityMode.CombinedAll)
                                    {
                                        // 1. 볼록 껍질 (ConvexHull, 주황/노랑 외곽선)
                                        OpenCvSharp.Point[] hullPts = Cv2.ConvexHull(cnt);
                                        Cv2.Polylines(_destImage, new[] { hullPts }, true, new Scalar(0, 165, 255), 2, LineTypes.AntiAlias);

                                        // 2. 오목 결함 (ConvexityDefects) 깊이 계산
                                        int[] hullIndices = Cv2.ConvexHullIndices(cnt);
                                        int objDefects = 0;
                                        double maxDepth = 0.0;

                                        if (hullIndices.Length >= 3 && cnt.Length >= 4)
                                        {
                                            Vec4i[] defects = Cv2.ConvexityDefects(cnt, hullIndices);
                                            foreach (var d in defects)
                                            {
                                                double depthPx = d.Item3 / 256.0; // 고정소수점(1/256 px) -> 실수 px
                                                if (depthPx < pcParams.MinDefectDepthPx) continue;

                                                objDefects++;
                                                totalDefects++;
                                                if (depthPx > maxDepth) maxDepth = depthPx;

                                                var startPt = cnt[d.Item0];
                                                var endPt = cnt[d.Item1];
                                                var farPt = cnt[d.Item2];
                                                var midPt = new OpenCvSharp.Point((startPt.X + endPt.X) / 2, (startPt.Y + endPt.Y) / 2);

                                                Cv2.Line(_destImage, midPt, farPt, new Scalar(220, 0, 220), 2, LineTypes.AntiAlias);
                                                Cv2.Circle(_destImage, farPt, 5, new Scalar(0, 0, 255), -1);
                                            }
                                        }

                                        if (objDefects > 0)
                                        {
                                            string defTxt = $"Defects:{objDefects} (Max:{maxDepth:F1}px)";
                                            Cv2.PutText(_destImage, defTxt, new OpenCvSharp.Point(rect.X, Math.Min(_destImage.Rows - 8, rect.Bottom + 16)),
                                                HersheyFonts.HersheySimplex, 0.42, new Scalar(0, 0, 210), 1, LineTypes.AntiAlias);
                                        }
                                    }
                                }

                                resultMessage += $": Polygon & Convexity ({pcParams.Mode}, eps={pcParams.EpsilonRatio:F3}) Objects={objCount}, Defects={totalDefects}";
                            }
                        }
                        break;

                    case "Hu Moments Shape Matching":
                        if (parameters is HuMomentsMatchParams huParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat gray = new Mat())
                            using (Mat bin = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);
                                ThresholdTypes thType = huParams.InvertBinary ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
                                Cv2.Threshold(gray, bin, huParams.ThresholdValue, 255, thType);

                                Cv2.FindContours(bin, out OpenCvSharp.Point[][] rawContours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

                                // 면적 필터링 후 위->아래, 좌->우 순으로 정렬하여 기준 객체 번호 고정
                                var validList = rawContours
                                    .Where(c => Cv2.ContourArea(c) >= huParams.MinArea)
                                    .Select(c => new { Contour = c, Rect = Cv2.BoundingRect(c) })
                                    .OrderBy(item => item.Rect.Y / 150)
                                    .ThenBy(item => item.Rect.X)
                                    .ToList();

                                _destImage = srcBgr.Clone();
                                if (validList.Count == 0)
                                {
                                    resultMessage += ": Hu Shape Matching - No valid contours found.";
                                    break;
                                }

                                ShapeMatchModes matchMode = huParams.MatchMode switch
                                {
                                    HuMatchMode.I2_DirectLog => ShapeMatchModes.I2,
                                    HuMatchMode.I3_MaxRatio => ShapeMatchModes.I3,
                                    _ => ShapeMatchModes.I1
                                };

                                int refIdx = Math.Clamp(huParams.ReferenceIndex - 1, 0, validList.Count - 1);
                                var refCnt = validList[refIdx].Contour;

                                // 기준 객체의 7가지 Hu 불변 모멘트 계산
                                Moments refMom = Cv2.Moments(refCnt);
                                double[] refHu = refMom.HuMoments();
                                double logH1 = refHu[0] != 0 ? -Math.Sign(refHu[0]) * Math.Log10(Math.Abs(refHu[0])) : 0.0;

                                int matchedCount = 0;
                                for (int i = 0; i < validList.Count; i++)
                                {
                                    var cnt = validList[i].Contour;
                                    var rect = validList[i].Rect;
                                    double dist = Cv2.MatchShapes(refCnt, cnt, matchMode, 0.0);

                                    Scalar color;
                                    string label;
                                    if (i == refIdx)
                                    {
                                        color = new Scalar(255, 160, 0); // 기준 양품(파랑/시안)
                                        label = $"REF #{i + 1} (H1:{logH1:F2})";
                                    }
                                    else if (dist <= huParams.MaxMatchDistance)
                                    {
                                        matchedCount++;
                                        color = new Scalar(0, 185, 0); // 양품 일치(초록)
                                        label = $"OK #{i + 1} (d:{dist:F3})";
                                    }
                                    else
                                    {
                                        color = new Scalar(0, 0, 225); // 불량/이형(빨강)
                                        label = $"NG #{i + 1} (d:{dist:F3})";
                                    }

                                    Cv2.DrawContours(_destImage, new[] { cnt }, -1, color, 3, LineTypes.AntiAlias);
                                    Cv2.PutText(_destImage, label, new OpenCvSharp.Point(rect.X, Math.Max(18, rect.Y - 6)),
                                        HersheyFonts.HersheySimplex, 0.48, color, 2, LineTypes.AntiAlias);
                                }

                                resultMessage += $": Hu Matching ({matchMode}, Ref=#{refIdx + 1}, Thr={huParams.MaxMatchDistance:F2}) OK={matchedCount}/{validList.Count - 1}";
                            }
                        }
                        break;

                    case "Template Matching (NMS)":
                        if (parameters is TemplateMatchingParams tmParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat gray = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);

                                int tx = Math.Clamp((int)(gray.Cols * tmParams.RoiXPercent / 100.0), 0, gray.Cols - 16);
                                int ty = Math.Clamp((int)(gray.Rows * tmParams.RoiYPercent / 100.0), 0, gray.Rows - 16);
                                int tw = Math.Clamp((int)(gray.Cols * tmParams.RoiWPercent / 100.0), 12, gray.Cols - tx);
                                int th = Math.Clamp((int)(gray.Rows * tmParams.RoiHPercent / 100.0), 12, gray.Rows - ty);
                                var tplRect = new OpenCvSharp.Rect(tx, ty, tw, th);

                                TemplateMatchModes mode = tmParams.MatchMode switch
                                {
                                    TemplateMatchModeOption.CCorrNormed => TemplateMatchModes.CCorrNormed,
                                    TemplateMatchModeOption.SqDiffNormed => TemplateMatchModes.SqDiffNormed,
                                    _ => TemplateMatchModes.CCoeffNormed
                                };

                                using (Mat templ = new Mat(gray, tplRect))
                                using (Mat res = new Mat())
                                {
                                    Cv2.MatchTemplate(gray, templ, res, mode);

                                    if (tmParams.DisplayMode == TemplateDisplayMode.ResponseHeatmap)
                                    {
                                        using (Mat scoreMap = new Mat())
                                        using (Mat map8u = new Mat())
                                        {
                                            if (mode == TemplateMatchModes.SqDiffNormed)
                                                Cv2.Subtract(new Scalar(1.0), res, scoreMap);
                                            else
                                                res.CopyTo(scoreMap);

                                            Cv2.Normalize(scoreMap, scoreMap, 0, 255, NormTypes.MinMax);
                                            scoreMap.ConvertTo(map8u, MatType.CV_8UC1);
                                            _destImage = new Mat();
                                            Cv2.ApplyColorMap(map8u, _destImage, ColormapTypes.Jet);
                                        }
                                        resultMessage += $": Template Matching Heatmap ({mode}, Tpl={tw}x{th})";
                                    }
                                    else
                                    {
                                        // 1. 임계값 이상 후보 수집 (SqDiffNormed는 1 - val로 변환)
                                        var candidates = new List<(OpenCvSharp.Rect Box, float Score)>();
                                        var rIdx = res.GetGenericIndexer<float>();
                                        for (int y = 0; y < res.Rows; y++)
                                        {
                                            for (int x = 0; x < res.Cols; x++)
                                            {
                                                float s = mode == TemplateMatchModes.SqDiffNormed ? (1.0f - rIdx[y, x]) : rIdx[y, x];
                                                if (s >= tmParams.ScoreThreshold)
                                                    candidates.Add((new OpenCvSharp.Rect(x, y, tw, th), s));
                                            }
                                        }

                                        // 2. 점수 내림차순 정렬 후 Greedy NMS (비최대 억제)
                                        candidates.Sort((a, b) => b.Score.CompareTo(a.Score));
                                        var kept = new List<(OpenCvSharp.Rect Box, float Score)>();
                                        foreach (var cand in candidates)
                                        {
                                            bool suppressed = false;
                                            foreach (var k in kept)
                                            {
                                                var inter = cand.Box.Intersect(k.Box);
                                                double interArea = inter.Width > 0 && inter.Height > 0 ? (double)inter.Width * inter.Height : 0.0;
                                                double unionArea = (double)cand.Box.Width * cand.Box.Height + (double)k.Box.Width * k.Box.Height - interArea;
                                                if (unionArea > 0 && (interArea / unionArea) > tmParams.NmsIouThreshold)
                                                {
                                                    suppressed = true;
                                                    break;
                                                }
                                            }
                                            if (!suppressed) kept.Add(cand);
                                        }

                                        _destImage = srcBgr.Clone();
                                        // 기준 템플릿 ROI (파란색 박스)
                                        Cv2.Rectangle(_destImage, tplRect, new Scalar(255, 180, 0), 3);

                                        int idx = 0;
                                        foreach (var k in kept)
                                        {
                                            idx++;
                                            Cv2.Rectangle(_destImage, k.Box, new Scalar(0, 255, 0), 2);
                                            Cv2.PutText(_destImage, $"#{idx} ({k.Score:F2})", new OpenCvSharp.Point(k.Box.X, Math.Max(16, k.Box.Y - 4)),
                                                HersheyFonts.HersheySimplex, 0.45, new Scalar(0, 255, 255), 1, LineTypes.AntiAlias);
                                        }

                                        resultMessage += $": Template Matching ({mode}, Thr={tmParams.ScoreThreshold:F2}) Raw={candidates.Count} -> NMS={kept.Count}";
                                    }
                                }
                            }
                        }
                        break;

                    case "Corner Detection (Sub-pixel)":
                        if (parameters is CornerDetectionParams cdParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat gray = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);
                                _destImage = srcBgr.Clone();

                                if (cdParams.Method == CornerDetectorMethod.Harris)
                                {
                                    using (Mat harris = new Mat())
                                    using (Mat dilated = new Mat())
                                    {
                                        Cv2.CornerHarris(gray, harris, cdParams.BlockSize, 3, cdParams.HarrisK);
                                        Cv2.MinMaxLoc(harris, out _, out double maxR);
                                        Cv2.Dilate(harris, dilated, null);

                                        double thresh = maxR * cdParams.QualityLevel;
                                        var hIdx = harris.GetGenericIndexer<float>();
                                        var dIdx = dilated.GetGenericIndexer<float>();
                                        int hCount = 0;

                                        for (int y = 2; y < harris.Rows - 2; y++)
                                        {
                                            for (int x = 2; x < harris.Cols - 2; x++)
                                            {
                                                float v = hIdx[y, x];
                                                if (v > thresh && v >= dIdx[y, x])
                                                {
                                                    Cv2.Circle(_destImage, new OpenCvSharp.Point(x, y), 4, new Scalar(0, 0, 255), -1);
                                                    hCount++;
                                                }
                                            }
                                        }
                                        resultMessage += $": Harris Corner (Block={cdParams.BlockSize}, k={cdParams.HarrisK:F2}) Detected={hCount} corners";
                                    }
                                }
                                else
                                {
                                    Point2f[] corners = Cv2.GoodFeaturesToTrack(
                                        gray, cdParams.MaxCorners, cdParams.QualityLevel, cdParams.MinDistance,
                                        null, cdParams.BlockSize, false, cdParams.HarrisK);

                                    Point2f[] origCorners = corners.ToArray();
                                    double avgShift = 0.0;

                                    if (cdParams.Method == CornerDetectorMethod.ShiTomasi_SubPix && corners.Length > 0)
                                    {
                                        var win = new OpenCvSharp.Size(cdParams.SubPixWinSize, cdParams.SubPixWinSize);
                                        var zeroZone = new OpenCvSharp.Size(-1, -1);
                                        var criteria = new TermCriteria(CriteriaTypes.Eps | CriteriaTypes.MaxIter, 40, 0.001);
                                        corners = Cv2.CornerSubPix(gray, corners, win, zeroZone, criteria);

                                        double sumShift = 0;
                                        for (int i = 0; i < corners.Length; i++)
                                        {
                                            double dx = corners[i].X - origCorners[i].X;
                                            double dy = corners[i].Y - origCorners[i].Y;
                                            sumShift += Math.Sqrt(dx * dx + dy * dy);
                                        }
                                        avgShift = sumShift / corners.Length;
                                    }

                                    for (int i = 0; i < corners.Length; i++)
                                    {
                                        var pt = new OpenCvSharp.Point((int)Math.Round(corners[i].X), (int)Math.Round(corners[i].Y));
                                        if (cdParams.Method == CornerDetectorMethod.ShiTomasi_SubPix)
                                        {
                                            Cv2.DrawMarker(_destImage, pt, new Scalar(255, 255, 0), MarkerTypes.Cross, 11, 2);
                                            if (i < 6)
                                            {
                                                Cv2.PutText(_destImage, $"({corners[i].X:F2},{corners[i].Y:F2})",
                                                    new OpenCvSharp.Point(pt.X + 6, Math.Max(15, pt.Y - 4)),
                                                    HersheyFonts.HersheySimplex, 0.38, new Scalar(0, 255, 255), 1, LineTypes.AntiAlias);
                                            }
                                        }
                                        else
                                        {
                                            Cv2.Circle(_destImage, pt, 5, new Scalar(0, 255, 0), 2);
                                        }
                                    }

                                    resultMessage += cdParams.Method == CornerDetectorMethod.ShiTomasi_SubPix
                                        ? $": Shi-Tomasi + CornerSubPix Detected={corners.Length} (AvgShift={avgShift:F3}px)"
                                        : $": Shi-Tomasi GoodFeaturesToTrack Detected={corners.Length} corners";
                                }
                            }
                        }
                        break;

                    case "Keypoints (SIFT / ORB / FAST)":
                        if (parameters is KeypointDetectorParams kpParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat gray = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);

                                KeyPoint[] keypoints;
                                var sw = System.Diagnostics.Stopwatch.StartNew();

                                if (kpParams.Detector == KeypointDetectorType.SIFT)
                                {
                                    using var sift = OpenCvSharp.Features2D.SIFT.Create(kpParams.MaxFeatures);
                                    keypoints = sift.Detect(gray);
                                }
                                else if (kpParams.Detector == KeypointDetectorType.ORB)
                                {
                                    using var orb = ORB.Create(kpParams.MaxFeatures);
                                    keypoints = orb.Detect(gray);
                                }
                                else
                                {
                                    using var fast = FastFeatureDetector.Create(kpParams.FastThreshold, true);
                                    keypoints = fast.Detect(gray);
                                }
                                sw.Stop();

                                _destImage = new Mat();
                                DrawMatchesFlags drawFlags = kpParams.DrawRichKeypoints
                                    ? DrawMatchesFlags.DrawRichKeypoints
                                    : DrawMatchesFlags.Default;

                                Cv2.DrawKeypoints(srcBgr, keypoints, _destImage, Scalar.All(-1), drawFlags);
                                resultMessage += $": {kpParams.Detector} Keypoints={keypoints.Length} ({sw.Elapsed.TotalMilliseconds:F1}ms, Rich={kpParams.DrawRichKeypoints})";
                            }
                        }
                        break;

                    case "Feature Matching (Ratio Test)":
                        if (parameters is FeatureMatchingParams fmParams)
                        {
                            using (Mat sceneBgr = new Mat())
                            using (Mat sceneGray = new Mat())
                            using (Mat queryBgr = new Mat())
                            using (Mat queryGray = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, sceneBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(sceneBgr);
                                Cv2.CvtColor(sceneBgr, sceneGray, ColorConversionCodes.BGR2GRAY);

                                if (!string.IsNullOrWhiteSpace(fmParams.TemplateImagePath) && File.Exists(fmParams.TemplateImagePath))
                                {
                                    using Mat tmp = Cv2.ImRead(fmParams.TemplateImagePath, ImreadModes.Color);
                                    tmp.CopyTo(queryBgr);
                                }
                                else
                                {
                                    // 템플릿 미지정 시 원본을 25도 회전·0.85배 축소해 자체 비교
                                    using Mat rotMat = Cv2.GetRotationMatrix2D(new Point2f(sceneBgr.Cols / 2f, sceneBgr.Rows / 2f), 25, 0.85);
                                    Cv2.WarpAffine(sceneBgr, queryBgr, rotMat, sceneBgr.Size());
                                }
                                Cv2.CvtColor(queryBgr, queryGray, ColorConversionCodes.BGR2GRAY);

                                KeyPoint[] kp1, kp2;
                                using Mat desc1 = new Mat();
                                using Mat desc2 = new Mat();
                                DMatch[][] knnMatches;

                                var sw = System.Diagnostics.Stopwatch.StartNew();
                                if (fmParams.MatcherMode == FeatureMatcherOption.ORB_BF_Hamming)
                                {
                                    using var orb = ORB.Create(1000);
                                    orb.DetectAndCompute(queryGray, null, out kp1, desc1);
                                    orb.DetectAndCompute(sceneGray, null, out kp2, desc2);
                                    using var bf = new BFMatcher(NormTypes.Hamming, crossCheck: false);
                                    knnMatches = bf.KnnMatch(desc1, desc2, k: 2);
                                }
                                else
                                {
                                    using var sift = OpenCvSharp.Features2D.SIFT.Create(800);
                                    sift.DetectAndCompute(queryGray, null, out kp1, desc1);
                                    sift.DetectAndCompute(sceneGray, null, out kp2, desc2);
                                    if (fmParams.MatcherMode == FeatureMatcherOption.SIFT_FLANN)
                                    {
                                        using var flann = new FlannBasedMatcher();
                                        knnMatches = flann.KnnMatch(desc1, desc2, k: 2);
                                    }
                                    else
                                    {
                                        using var bf = new BFMatcher(NormTypes.L2, crossCheck: false);
                                        knnMatches = bf.KnnMatch(desc1, desc2, k: 2);
                                    }
                                }
                                sw.Stop();

                                var goodMatches = new List<DMatch>();
                                foreach (var pair in knnMatches)
                                {
                                    if (pair.Length >= 2 && pair[0].Distance < fmParams.RatioThreshold * pair[1].Distance)
                                        goodMatches.Add(pair[0]);
                                }

                                goodMatches.Sort((a, b) => a.Distance.CompareTo(b.Distance));
                                var drawList = goodMatches.Take(fmParams.MaxDrawMatches).ToList();

                                _destImage = new Mat();
                                Cv2.DrawMatches(queryBgr, kp1, sceneBgr, kp2, drawList, _destImage,
                                    matchColor: new Scalar(0, 230, 0), singlePointColor: new Scalar(120, 120, 120),
                                    flags: DrawMatchesFlags.NotDrawSinglePoints);

                                resultMessage += $": {fmParams.MatcherMode} (Ratio={fmParams.RatioThreshold:F2}, {sw.Elapsed.TotalMilliseconds:F1}ms) Good={goodMatches.Count}/{knnMatches.Length}";
                            }
                        }
                        break;

                    case "Homography GMF (RANSAC)":
                        if (parameters is HomographyGmfParams gmfParams)
                        {
                            using (Mat sceneBgr = new Mat())
                            using (Mat sceneGray = new Mat())
                            using (Mat queryBgr = new Mat())
                            using (Mat queryGray = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, sceneBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(sceneBgr);
                                Cv2.CvtColor(sceneBgr, sceneGray, ColorConversionCodes.BGR2GRAY);

                                if (!string.IsNullOrWhiteSpace(gmfParams.TemplateImagePath) && File.Exists(gmfParams.TemplateImagePath))
                                {
                                    using Mat tmp = Cv2.ImRead(gmfParams.TemplateImagePath, ImreadModes.Color);
                                    tmp.CopyTo(queryBgr);
                                }
                                else
                                {
                                    using Mat rotMat = Cv2.GetRotationMatrix2D(new Point2f(sceneBgr.Cols / 2f, sceneBgr.Rows / 2f), 20, 0.85);
                                    Cv2.WarpAffine(sceneBgr, queryBgr, rotMat, sceneBgr.Size());
                                }
                                Cv2.CvtColor(queryBgr, queryGray, ColorConversionCodes.BGR2GRAY);

                                using var sift = OpenCvSharp.Features2D.SIFT.Create(1000);
                                using Mat desc1 = new Mat();
                                using Mat desc2 = new Mat();
                                sift.DetectAndCompute(queryGray, null, out KeyPoint[] kp1, desc1);
                                sift.DetectAndCompute(sceneGray, null, out KeyPoint[] kp2, desc2);

                                using var flann = new FlannBasedMatcher();
                                DMatch[][] knn = flann.KnnMatch(desc1, desc2, k: 2);

                                var good = new List<DMatch>();
                                foreach (var pair in knn)
                                {
                                    if (pair.Length >= 2 && pair[0].Distance < gmfParams.RatioThreshold * pair[1].Distance)
                                        good.Add(pair[0]);
                                }

                                if (good.Count < gmfParams.MinInliers)
                                {
                                    _destImage = sceneBgr.Clone();
                                    resultMessage += $": GMF Failed (GoodMatches={good.Count} < Min={gmfParams.MinInliers})";
                                    break;
                                }

                                Point2d[] srcPts = good.Select(m => new Point2d(kp1[m.QueryIdx].Pt.X, kp1[m.QueryIdx].Pt.Y)).ToArray();
                                Point2d[] dstPts = good.Select(m => new Point2d(kp2[m.TrainIdx].Pt.X, kp2[m.TrainIdx].Pt.Y)).ToArray();

                                using Mat inlierMask = new Mat();
                                using Mat H = Cv2.FindHomography(InputArray.Create(srcPts), InputArray.Create(dstPts),
                                    HomographyMethods.Ransac, gmfParams.RansacReprojThreshold, inlierMask);

                                if (H.Empty())
                                {
                                    _destImage = sceneBgr.Clone();
                                    resultMessage += ": GMF Failed (Homography matrix empty)";
                                    break;
                                }

                                byte[] maskBytes = new byte[good.Count];
                                if (!inlierMask.Empty())
                                    Marshal.Copy(inlierMask.Data, maskBytes, 0, Math.Min(good.Count, (int)inlierMask.Total()));
                                int inlierCount = maskBytes.Count(b => b != 0);

                                // 기준 모델의 4개 모서리를 호모그래피 행렬 H로 원근 투영
                                Point2f[] modelCorners =
                                {
                                    new Point2f(0, 0),
                                    new Point2f(queryBgr.Cols - 1, 0),
                                    new Point2f(queryBgr.Cols - 1, queryBgr.Rows - 1),
                                    new Point2f(0, queryBgr.Rows - 1)
                                };
                                Point2f[] sceneCorners = Cv2.PerspectiveTransform(modelCorners, H);

                                double angleDeg = Math.Atan2(sceneCorners[1].Y - sceneCorners[0].Y, sceneCorners[1].X - sceneCorners[0].X) * 180.0 / Math.PI;
                                float cx = sceneCorners.Average(pt => pt.X);
                                float cy = sceneCorners.Average(pt => pt.Y);

                                if (gmfParams.DisplayMode == GmfDisplayMode.SceneLocalizationOnly)
                                {
                                    _destImage = sceneBgr.Clone();
                                    OpenCvSharp.Point[] poly = sceneCorners.Select(pt => new OpenCvSharp.Point((int)Math.Round(pt.X), (int)Math.Round(pt.Y))).ToArray();
                                    Cv2.Polylines(_destImage, new[] { poly }, true, new Scalar(0, 255, 0), 3, LineTypes.AntiAlias);
                                    foreach (var pt in poly)
                                        Cv2.Circle(_destImage, pt, 5, new Scalar(0, 0, 255), -1);

                                    var centerPt = new OpenCvSharp.Point((int)Math.Round(cx), (int)Math.Round(cy));
                                    Cv2.DrawMarker(_destImage, centerPt, new Scalar(0, 255, 255), MarkerTypes.Cross, 18, 2);
                                    Cv2.PutText(_destImage, $"GMF Angle:{angleDeg:F1}deg (Inliers:{inlierCount})",
                                        new OpenCvSharp.Point(Math.Max(10, centerPt.X - 95), Math.Max(22, centerPt.Y - 12)),
                                        HersheyFonts.HersheySimplex, 0.52, new Scalar(0, 255, 255), 2, LineTypes.AntiAlias);
                                }
                                else
                                {
                                    _destImage = new Mat();
                                    var inlierMatches = new List<DMatch>();
                                    for (int i = 0; i < good.Count; i++)
                                        if (maskBytes[i] != 0) inlierMatches.Add(good[i]);

                                    Cv2.DrawMatches(queryBgr, kp1, sceneBgr, kp2, inlierMatches, _destImage,
                                        matchColor: new Scalar(0, 230, 0), singlePointColor: new Scalar(120, 120, 120),
                                        flags: DrawMatchesFlags.NotDrawSinglePoints);

                                    OpenCvSharp.Point[] shiftedPoly = sceneCorners
                                        .Select(pt => new OpenCvSharp.Point((int)Math.Round(pt.X) + queryBgr.Cols, (int)Math.Round(pt.Y))).ToArray();
                                    Cv2.Polylines(_destImage, new[] { shiftedPoly }, true, new Scalar(0, 255, 255), 3, LineTypes.AntiAlias);
                                }

                                resultMessage += $": GMF RANSAC (Reproj={gmfParams.RansacReprojThreshold:F1}px) Inliers={inlierCount}/{good.Count}, Angle={angleDeg:F1}deg";
                            }
                        }
                        break;

                    case "DFT Frequency Filtering":
                        if (parameters is DftFilterParams dftParams)
                        {
                            using (Mat gray = new Mat())
                            {
                                if (_srcImage.Channels() == 3)
                                    Cv2.CvtColor(_srcImage, gray, ColorConversionCodes.BGR2GRAY);
                                else
                                    _srcImage.CopyTo(gray);

                                int optRows = Cv2.GetOptimalDFTSize(gray.Rows);
                                int optCols = Cv2.GetOptimalDFTSize(gray.Cols);
                                using Mat padded = new Mat();
                                Cv2.CopyMakeBorder(gray, padded, 0, optRows - gray.Rows, 0, optCols - gray.Cols, BorderTypes.Constant, Scalar.All(0));

                                using Mat floatImg = new Mat();
                                padded.ConvertTo(floatImg, MatType.CV_32FC1);
                                using Mat zeros = Mat.Zeros(padded.Size(), MatType.CV_32FC1);
                                using Mat complexI = new Mat();
                                Cv2.Merge(new[] { floatImg, zeros }, complexI);

                                Cv2.Dft(complexI, complexI);

                                // 4사분면 시프트(FFT Shift) 헬퍼
                                void FftShift(Mat m)
                                {
                                    int cx = m.Cols / 2, cy = m.Rows / 2;
                                    using Mat q0 = new Mat(m, new OpenCvSharp.Rect(0, 0, cx, cy));
                                    using Mat q1 = new Mat(m, new OpenCvSharp.Rect(cx, 0, cx, cy));
                                    using Mat q2 = new Mat(m, new OpenCvSharp.Rect(0, cy, cx, cy));
                                    using Mat q3 = new Mat(m, new OpenCvSharp.Rect(cx, cy, cx, cy));
                                    using Mat tmp = new Mat();
                                    q0.CopyTo(tmp); q3.CopyTo(q0); tmp.CopyTo(q3);
                                    q1.CopyTo(tmp); q2.CopyTo(q1); tmp.CopyTo(q2);
                                }

                                FftShift(complexI);

                                if (dftParams.FilterMode == DftFilterMode.MagnitudeSpectrum)
                                {
                                    Mat[] planes = Cv2.Split(complexI);
                                    using Mat mag = new Mat();
                                    Cv2.Magnitude(planes[0], planes[1], mag);
                                    Cv2.Add(mag, Scalar.All(1.0), mag);
                                    Cv2.Log(mag, mag);
                                    Cv2.Normalize(mag, mag, 0, 255, NormTypes.MinMax);
                                    using Mat mag8u = new Mat();
                                    mag.ConvertTo(mag8u, MatType.CV_8UC1);
                                    _destImage = new Mat();
                                    Cv2.ApplyColorMap(mag8u, _destImage, ColormapTypes.Inferno);
                                    foreach (var pl in planes) pl.Dispose();
                                    resultMessage += $": DFT Magnitude Spectrum ({optCols}x{optRows} optimal size)";
                                }
                                else
                                {
                                    // 주파수 마스크 생성 (2채널 CV_32FC2)
                                    using Mat mask1c = new Mat(complexI.Size(), MatType.CV_32FC1,
                                        dftParams.FilterMode == DftFilterMode.BandStopNotch ? Scalar.All(1.0) : Scalar.All(0.0));
                                    var center = new OpenCvSharp.Point(complexI.Cols / 2, complexI.Rows / 2);

                                    if (dftParams.FilterMode == DftFilterMode.LowPassFilter)
                                    {
                                        Cv2.Circle(mask1c, center, dftParams.CutoffRadius, Scalar.All(1.0), -1);
                                    }
                                    else if (dftParams.FilterMode == DftFilterMode.HighPassFilter)
                                    {
                                        mask1c.SetTo(Scalar.All(1.0));
                                        Cv2.Circle(mask1c, center, dftParams.CutoffRadius, Scalar.All(0.0), -1);
                                    }
                                    else
                                    {
                                        // Band-Stop Ring: 중심에서 CutoffRadius ± BandWidth/2 구간 차단
                                        Cv2.Circle(mask1c, center, dftParams.CutoffRadius, Scalar.All(0.0), dftParams.BandWidth);
                                    }

                                    using Mat mask2c = new Mat();
                                    Cv2.Merge(new[] { mask1c, mask1c }, mask2c);
                                    Cv2.Multiply(complexI, mask2c, complexI);

                                    FftShift(complexI);
                                    using Mat inv = new Mat();
                                    Cv2.Idft(complexI, inv, DftFlags.Scale | DftFlags.RealOutput);
                                    using Mat cropped = new Mat(inv, new OpenCvSharp.Rect(0, 0, gray.Cols, gray.Rows));
                                    using Mat out8u = new Mat();
                                    if (dftParams.FilterMode == DftFilterMode.HighPassFilter)
                                    {
                                        Cv2.Normalize(cropped, cropped, 0, 255, NormTypes.MinMax);
                                        cropped.ConvertTo(out8u, MatType.CV_8UC1);
                                    }
                                    else
                                    {
                                        cropped.ConvertTo(out8u, MatType.CV_8UC1);
                                    }
                                    _destImage = new Mat();
                                    Cv2.CvtColor(out8u, _destImage, ColorConversionCodes.GRAY2BGR);
                                    resultMessage += $": DFT {dftParams.FilterMode} (R={dftParams.CutoffRadius}, W={dftParams.BandWidth})";
                                }
                            }
                        }
                        break;

                    case "Image Inpainting (Telea / NS)":
                        if (parameters is InpaintingParams inpParams)
                        {
                            using (Mat srcBgr = new Mat())
                            using (Mat mask = new Mat())
                            {
                                if (_srcImage.Channels() == 1)
                                    Cv2.CvtColor(_srcImage, srcBgr, ColorConversionCodes.GRAY2BGR);
                                else
                                    _srcImage.CopyTo(srcBgr);

                                // 순백색 스크래치/마킹 픽셀(R,G,B 모두 MaskThreshold 이상) 자동 마스크 추출
                                Cv2.InRange(srcBgr, Scalar.All(inpParams.MaskThreshold), Scalar.All(255), mask);
                                if (inpParams.MaskDilation > 0)
                                {
                                    using Mat k = Cv2.GetStructuringElement(MorphShapes.Ellipse, new OpenCvSharp.Size(3, 3));
                                    Cv2.Dilate(mask, mask, k, iterations: inpParams.MaskDilation);
                                }

                                int damagedPx = Cv2.CountNonZero(mask);

                                if (inpParams.Algorithm == InpaintAlgorithmOption.ShowScratchMask)
                                {
                                    _destImage = new Mat();
                                    Cv2.CvtColor(mask, _destImage, ColorConversionCodes.GRAY2BGR);
                                    resultMessage += $": Inpaint Scratch Mask (Thr={inpParams.MaskThreshold}) Damaged={damagedPx}px";
                                }
                                else
                                {
                                    InpaintMethod method = inpParams.Algorithm == InpaintAlgorithmOption.NS_NavierStokes
                                        ? InpaintMethod.NS
                                        : InpaintMethod.Telea;

                                    _destImage = new Mat();
                                    var sw = System.Diagnostics.Stopwatch.StartNew();
                                    Cv2.Inpaint(srcBgr, mask, _destImage, inpParams.InpaintRadius, method);
                                    sw.Stop();
                                    resultMessage += $": Inpaint ({method}, R={inpParams.InpaintRadius:F1}, {sw.Elapsed.TotalMilliseconds:F1}ms) Restored={damagedPx}px";
                                }
                            }
                        }
                        break;

                    case "Non-Local Means Denoising":
                        {
                            if (parameters is NonLocalMeansParams nlmParams)
                            {
                                using Mat srcBgr = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));

                                _destImage = new Mat();
                                var sw = System.Diagnostics.Stopwatch.StartNew();

                                if (nlmParams.Mode == NlmModeOption.GaussianComparison)
                                {
                                    Cv2.GaussianBlur(srcBgr, _destImage, new OpenCvSharp.Size(7, 7), 1.8);
                                    sw.Stop();
                                    double psnr = Cv2.PSNR(srcBgr, _destImage);
                                    resultMessage += $": GaussianBlur 7x7 Comparison ({sw.Elapsed.TotalMilliseconds:F1}ms) Diff-PSNR={psnr:F2}dB";
                                }
                                else if (nlmParams.Mode == NlmModeOption.FastNlMeansGray)
                                {
                                    using Mat gray = new Mat();
                                    using Mat denoised = new Mat();
                                    Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);
                                    Cv2.FastNlMeansDenoising(gray, denoised, nlmParams.H, nlmParams.TemplateWindowSize, nlmParams.SearchWindowSize);
                                    sw.Stop();
                                    Cv2.CvtColor(denoised, _destImage, ColorConversionCodes.GRAY2BGR);
                                    double psnr = Cv2.PSNR(gray, denoised);
                                    resultMessage += $": NLM Gray (h={nlmParams.H:F1}, T={nlmParams.TemplateWindowSize}, S={nlmParams.SearchWindowSize}, {sw.Elapsed.TotalMilliseconds:F1}ms) Diff-PSNR={psnr:F2}dB";
                                }
                                else
                                {
                                    Cv2.FastNlMeansDenoisingColored(srcBgr, _destImage, nlmParams.H, nlmParams.HColor, nlmParams.TemplateWindowSize, nlmParams.SearchWindowSize);
                                    sw.Stop();
                                    double psnr = Cv2.PSNR(srcBgr, _destImage);
                                    resultMessage += $": NLM Colored (h={nlmParams.H:F1}, hc={nlmParams.HColor:F1}, T={nlmParams.TemplateWindowSize}, S={nlmParams.SearchWindowSize}, {sw.Elapsed.TotalMilliseconds:F1}ms) Diff-PSNR={psnr:F2}dB";
                                }
                            }
                        }
                        break;

                    case "1D Edge Caliper Metrology":
                        {
                            if (parameters is EdgeCaliperParams calParams)
                            {
                                using Mat srcBgr = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));
                                using Mat gray = new Mat();
                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);

                                int w = gray.Width;
                                int h = gray.Height;
                                int bandH = Math.Min(calParams.RoiHeight, h - 4);
                                int centerY = (int)(h * calParams.RoiYPercent / 100.0);
                                int y0 = Math.Clamp(centerY - bandH / 2, 0, h - bandH);
                                var roiRect = new OpenCvSharp.Rect(0, y0, w, bandH);

                                using Mat band = new Mat(gray, roiRect);
                                using Mat profileMat = new Mat();
                                // 2D ROI 밴드를 수직 평균(Reduce)하여 노이즈가 억제된 1D 휘도 프로파일 생성
                                Cv2.Reduce(band, profileMat, ReduceDimension.Row, ReduceTypes.Avg, (int)MatType.CV_64FC1);

                                if (calParams.SmoothSigma > 0.05)
                                {
                                    int ksize = Math.Max(3, (int)(calParams.SmoothSigma * 4) | 1);
                                    Cv2.GaussianBlur(profileMat, profileMat, new OpenCvSharp.Size(ksize, 1), calParams.SmoothSigma);
                                }

                                double[] prof = new double[w];
                                double[] deriv = new double[w];
                                for (int x = 0; x < w; x++) prof[x] = profileMat.At<double>(0, x);
                                for (int x = 1; x < w - 1; x++) deriv[x] = (prof[x + 1] - prof[x - 1]) * 0.5;

                                // 국소 극값 + 3점 포물선 보간(Parabolic Sub-pixel Interpolation)
                                var edges = new List<(double X, bool IsRising, double Strength)>();
                                double thr = calParams.DerivativeThreshold;
                                for (int x = 3; x < w - 3; x++)
                                {
                                    double g = deriv[x];
                                    if (Math.Abs(g) < thr) continue;
                                    bool isPos = g > 0;
                                    bool isPeak = true;
                                    for (int k = -3; k <= 3; k++)
                                    {
                                        if (k == 0) continue;
                                        if (isPos ? (deriv[x + k] > g || (k < 0 && deriv[x + k] == g)) : (deriv[x + k] < g || (k < 0 && deriv[x + k] == g)))
                                        {
                                            isPeak = false;
                                            break;
                                        }
                                    }
                                    if (!isPeak) continue;

                                    // 3점 포물선 꼭짓점 서브픽셀 오프셋
                                    double denom = deriv[x - 1] - 2.0 * deriv[x] + deriv[x + 1];
                                    double delta = Math.Abs(denom) > 1e-6 ? 0.5 * (deriv[x - 1] - deriv[x + 1]) / denom : 0.0;
                                    delta = Math.Clamp(delta, -0.5, 0.5);
                                    double xSub = x + delta;

                                    if (calParams.Polarity == CaliperPolarityOption.RisingEdgesOnly && !isPos) continue;
                                    if (calParams.Polarity == CaliperPolarityOption.FallingEdgesOnly && isPos) continue;
                                    edges.Add((xSub, isPos, g));
                                }

                                _destImage = srcBgr.Clone();
                                // 캘리퍼 측정 밴드 시각화
                                Cv2.Rectangle(_destImage, roiRect, new Scalar(255, 220, 0), 2);
                                Cv2.Line(_destImage, new OpenCvSharp.Point(0, y0 + bandH / 2), new OpenCvSharp.Point(w - 1, y0 + bandH / 2), new Scalar(255, 220, 0), 1, LineTypes.AntiAlias);

                                // 엣지 틱 마크 그리기 (하강=빨강, 상승=초록)
                                foreach (var e in edges)
                                {
                                    int ix = (int)Math.Round(e.X);
                                    Scalar col = e.IsRising ? new Scalar(40, 230, 60) : new Scalar(40, 60, 255);
                                    Cv2.Line(_destImage, new OpenCvSharp.Point(ix, y0 - 8), new OpenCvSharp.Point(ix, y0 + bandH + 8), col, 2, LineTypes.AntiAlias);
                                    Cv2.Circle(_destImage, new OpenCvSharp.Point(ix, y0 + bandH / 2), 4, col, -1, LineTypes.AntiAlias);
                                }

                                // 폭(Width: Falling -> Rising 어두운 핀) 및 중심 피치(Pitch) 계측
                                var widths = new List<double>();
                                var centers = new List<double>();
                                if (calParams.Polarity == CaliperPolarityOption.AllPairs_WidthAndPitch)
                                {
                                    for (int i = 0; i < edges.Count - 1; i++)
                                    {
                                        if (!edges[i].IsRising && edges[i + 1].IsRising)
                                        {
                                            double x1 = edges[i].X;
                                            double x2 = edges[i + 1].X;
                                            double widthPx = x2 - x1;
                                            double cx = (x1 + x2) * 0.5;
                                            widths.Add(widthPx);
                                            centers.Add(cx);

                                            Cv2.ArrowedLine(_destImage, new OpenCvSharp.Point((int)x1, y0 - 16), new OpenCvSharp.Point((int)x2, y0 - 16), new Scalar(0, 255, 255), 1, LineTypes.AntiAlias, 0, 0.15);
                                            Cv2.PutText(_destImage, $"W={widthPx:F2}", new OpenCvSharp.Point((int)cx - 28, y0 - 24), HersheyFonts.HersheySimplex, 0.42, new Scalar(0, 255, 255), 1, LineTypes.AntiAlias);
                                        }
                                    }

                                    for (int i = 0; i < centers.Count - 1; i++)
                                    {
                                        double pitchPx = centers[i + 1] - centers[i];
                                        int py = y0 + bandH + 24;
                                        Cv2.Line(_destImage, new OpenCvSharp.Point((int)centers[i], py), new OpenCvSharp.Point((int)centers[i + 1], py), new Scalar(255, 180, 80), 1, LineTypes.AntiAlias);
                                        Cv2.PutText(_destImage, $"P={pitchPx:F2}", new OpenCvSharp.Point((int)((centers[i] + centers[i + 1]) * 0.5) - 28, py + 15), HersheyFonts.HersheySimplex, 0.38, new Scalar(255, 200, 100), 1, LineTypes.AntiAlias);
                                    }
                                }

                                // 하단 1D 휘도 및 미분 프로파일 오실로스코프 그래프 오버레이
                                if (calParams.ShowProfileGraph && h >= 200)
                                {
                                    int gh = 115;
                                    int gy0 = h - gh;
                                    using Mat panel = new Mat(_destImage, new OpenCvSharp.Rect(0, gy0, w, gh));
                                    using Mat darkBg = new Mat(panel.Size(), panel.Type(), new Scalar(18, 22, 28));
                                    Cv2.AddWeighted(panel, 0.25, darkBg, 0.75, 0, panel);
                                    Cv2.Line(_destImage, new OpenCvSharp.Point(0, gy0), new OpenCvSharp.Point(w - 1, gy0), new Scalar(120, 140, 160), 1);

                                    int zeroY = gy0 + gh / 2;
                                    Cv2.Line(_destImage, new OpenCvSharp.Point(0, zeroY), new OpenCvSharp.Point(w - 1, zeroY), new Scalar(70, 75, 85), 1);

                                    for (int x = 1; x < w; x++)
                                    {
                                        int iy1 = gy0 + gh - 8 - (int)(prof[x - 1] / 255.0 * (gh - 18));
                                        int iy2 = gy0 + gh - 8 - (int)(prof[x] / 255.0 * (gh - 18));
                                        Cv2.Line(_destImage, new OpenCvSharp.Point(x - 1, iy1), new OpenCvSharp.Point(x, iy2), new Scalar(230, 230, 230), 1, LineTypes.AntiAlias);

                                        int dy1 = Math.Clamp(zeroY - (int)(deriv[x - 1] * 0.8), gy0 + 4, h - 4);
                                        int dy2 = Math.Clamp(zeroY - (int)(deriv[x] * 0.8), gy0 + 4, h - 4);
                                        Cv2.Line(_destImage, new OpenCvSharp.Point(x - 1, dy1), new OpenCvSharp.Point(x, dy2), new Scalar(60, 220, 255), 1, LineTypes.AntiAlias);
                                    }
                                    Cv2.PutText(_destImage, "1D Profile: White=Intensity I(x), Cyan=1st Deriv dI/dx", new OpenCvSharp.Point(10, gy0 + 16), HersheyFonts.HersheySimplex, 0.42, new Scalar(200, 220, 240), 1, LineTypes.AntiAlias);
                                }

                                if (widths.Count > 0)
                                {
                                    double avgW = widths.Average();
                                    double minW = widths.Min();
                                    double avgP = centers.Count > 1 ? Enumerable.Range(0, centers.Count - 1).Select(i => centers[i + 1] - centers[i]).Average() : 0;
                                    resultMessage += $": 1D Caliper ({widths.Count} Pins) AvgW={avgW:F2}px, MinW={minW:F2}px, AvgPitch={avgP:F2}px";
                                }
                                else
                                {
                                    resultMessage += $": 1D Caliper ({calParams.Polarity}) Detected={edges.Count} Sub-pixel Edges";
                                }
                            }
                        }
                        break;

                    case "QR & Barcode Detection":
                        {
                            if (parameters is QrBarcodeParams qrParams)
                            {
                                using Mat srcBgr = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));
                                _destImage = srcBgr.Clone();

                                string decodedQr = "";
                                OpenCvSharp.Rect qrBounding = new OpenCvSharp.Rect();
                                int barcodeCount = 0;

                                // 1. QR Code 검출 및 디코딩 (OpenCV QRCodeDetector + 다중 스케일/블러 폴백)
                                if (qrParams.Mode == QrBarcodeModeOption.QrAndBarcodeCombined || qrParams.Mode == QrBarcodeModeOption.QrCodeOnly)
                                {
                                    using var qrDetector = new QRCodeDetector();
                                    using var straightQr = new Mat();
                                    using var grayQr = new Mat();
                                    Cv2.CvtColor(srcBgr, grayQr, ColorConversionCodes.BGR2GRAY);
                                    decodedQr = qrDetector.DetectAndDecode(grayQr, out Point2f[] qrPoints, straightQr);

                                    if (string.IsNullOrEmpty(decodedQr))
                                    {
                                        using var blurQr = new Mat();
                                        Cv2.GaussianBlur(grayQr, blurQr, new OpenCvSharp.Size(3, 3), 0.8);
                                        decodedQr = qrDetector.DetectAndDecode(blurQr, out qrPoints, straightQr);
                                    }
                                    if (string.IsNullOrEmpty(decodedQr))
                                    {
                                        // OpenCV QRCodeDetector가 초고대비 합성 패턴에서 놓칠 경우 1.5x 선형 리샘플링으로 재시도
                                        using var upQr = new Mat();
                                        Cv2.Resize(grayQr, upQr, new OpenCvSharp.Size(), 1.5, 1.5, InterpolationFlags.Linear);
                                        decodedQr = qrDetector.DetectAndDecode(upQr, out Point2f[] upPts, straightQr);
                                        if (upPts != null && upPts.Length >= 4)
                                            qrPoints = upPts.Select(pt => new Point2f(pt.X / 1.5f, pt.Y / 1.5f)).ToArray();
                                    }
                                    if (string.IsNullOrEmpty(decodedQr))
                                    {
                                        // 0.75x 다운샘플링 폴백
                                        using var dnQr = new Mat();
                                        Cv2.Resize(grayQr, dnQr, new OpenCvSharp.Size(), 0.75, 0.75, InterpolationFlags.Area);
                                        decodedQr = qrDetector.DetectAndDecode(dnQr, out Point2f[] dnPts, straightQr);
                                        if (dnPts != null && dnPts.Length >= 4)
                                            qrPoints = dnPts.Select(pt => new Point2f(pt.X / 0.75f, pt.Y / 0.75f)).ToArray();
                                    }

                                    if (qrPoints != null && qrPoints.Length >= 4)
                                    {
                                        var polyPts = qrPoints.Select(pt => new OpenCvSharp.Point((int)Math.Round(pt.X), (int)Math.Round(pt.Y))).ToArray();
                                        Cv2.Polylines(_destImage, new[] { polyPts }, true, new Scalar(40, 220, 60), 3, LineTypes.AntiAlias);
                                        foreach (var pt in polyPts)
                                            Cv2.Circle(_destImage, pt, 5, new Scalar(0, 140, 255), -1, LineTypes.AntiAlias);

                                        qrBounding = Cv2.BoundingRect(polyPts);
                                        string label = string.IsNullOrEmpty(decodedQr) ? "QR Detected" : $"QR: {decodedQr}";
                                        Cv2.Rectangle(_destImage, new OpenCvSharp.Rect(qrBounding.X, Math.Max(0, qrBounding.Y - 26), Math.Min(_destImage.Width - qrBounding.X, label.Length * 9 + 14), 24), new Scalar(30, 160, 50), -1);
                                        Cv2.PutText(_destImage, label, new OpenCvSharp.Point(qrBounding.X + 6, Math.Max(18, qrBounding.Y - 8)), HersheyFonts.HersheySimplex, 0.52, Scalar.White, 1, LineTypes.AntiAlias);

                                        // 정면 보정된 Straight QR 코드 썸네일 PIP 오버레이
                                        if (qrParams.ShowRectifiedQr && !straightQr.Empty() && _destImage.Width >= 220 && _destImage.Height >= 220)
                                        {
                                            int pipSize = 96;
                                            using Mat qrNorm = new Mat();
                                            straightQr.ConvertTo(qrNorm, MatType.CV_8UC1);
                                            using Mat qrResized = new Mat();
                                            Cv2.Resize(qrNorm, qrResized, new OpenCvSharp.Size(pipSize, pipSize), 0, 0, InterpolationFlags.Nearest);
                                            using Mat qrBgr = new Mat();
                                            Cv2.CvtColor(qrResized, qrBgr, ColorConversionCodes.GRAY2BGR);

                                            int px = _destImage.Width - pipSize - 14;
                                            int py = _destImage.Height - pipSize - 14;
                                            Cv2.Rectangle(_destImage, new OpenCvSharp.Rect(px - 4, py - 20, pipSize + 8, pipSize + 24), new Scalar(30, 35, 42), -1);
                                            Cv2.PutText(_destImage, "Straight QR", new OpenCvSharp.Point(px, py - 5), HersheyFonts.HersheySimplex, 0.42, new Scalar(100, 240, 120), 1, LineTypes.AntiAlias);
                                            qrBgr.CopyTo(new Mat(_destImage, new OpenCvSharp.Rect(px, py, pipSize, pipSize)));
                                        }
                                    }
                                }

                                // 2. 1D 바코드 영역 검출 (Scharr 수평-수직 기울기 차분 + 수평 모폴로지 닫힘)
                                if (qrParams.Mode == QrBarcodeModeOption.QrAndBarcodeCombined || qrParams.Mode == QrBarcodeModeOption.BarcodeRegionOnly)
                                {
                                    using Mat gray = new Mat();
                                    Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);
                                    using Mat gradX = new Mat();
                                    using Mat gradY = new Mat();
                                    Cv2.Scharr(gray, gradX, MatType.CV_32F, 1, 0);
                                    Cv2.Scharr(gray, gradY, MatType.CV_32F, 0, 1);

                                    using Mat absX = new Mat();
                                    using Mat absY = new Mat();
                                    Cv2.ConvertScaleAbs(gradX, absX);
                                    Cv2.ConvertScaleAbs(gradY, absY);

                                    // 수직 막대가 조밀한 1D 바코드는 |Gx|가 크고 |Gy|가 작음 -> |Gx| - |Gy| 강조
                                    using Mat diff = new Mat();
                                    Cv2.Subtract(absX, absY, diff);
                                    Cv2.Blur(diff, diff, new OpenCvSharp.Size(5, 5));

                                    using Mat bin = new Mat();
                                    Cv2.Threshold(diff, bin, 95, 255, ThresholdTypes.Binary);

                                    // QR 코드 영역이 이미 검출되었다면 1D 바코드 후보에서 마스킹 제외
                                    if (qrBounding.Width > 0 && qrBounding.Height > 0)
                                    {
                                        var padQr = new OpenCvSharp.Rect(
                                            Math.Max(0, qrBounding.X - 14),
                                            Math.Max(0, qrBounding.Y - 14),
                                            Math.Min(bin.Width - Math.Max(0, qrBounding.X - 14), qrBounding.Width + 28),
                                            Math.Min(bin.Height - Math.Max(0, qrBounding.Y - 14), qrBounding.Height + 28));
                                        Cv2.Rectangle(bin, padQr, Scalar.Black, -1);
                                    }

                                    using Mat morphKernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(qrParams.BarcodeKernelWidth, qrParams.BarcodeKernelHeight));
                                    using Mat closed = new Mat();
                                    Cv2.MorphologyEx(bin, closed, MorphTypes.Close, morphKernel);
                                    Cv2.Erode(closed, closed, new Mat(), iterations: 2);
                                    Cv2.Dilate(closed, closed, new Mat(), iterations: 3);

                                    Cv2.FindContours(closed, out OpenCvSharp.Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
                                    foreach (var c in contours)
                                    {
                                        double area = Cv2.ContourArea(c);
                                        if (area < qrParams.MinBarcodeArea) continue;
                                        RotatedRect rr = Cv2.MinAreaRect(c);
                                        float longSide = Math.Max(rr.Size.Width, rr.Size.Height);
                                        float shortSide = Math.Max(1f, Math.Min(rr.Size.Width, rr.Size.Height));
                                        double rectFill = area / (longSide * shortSide);
                                        var brCheck = Cv2.BoundingRect(c);
                                        if (longSide / shortSide < 1.35f || shortSide < 45f || rectFill < 0.55 || brCheck.Width < brCheck.Height) continue;

                                        barcodeCount++;
                                        var boxPts = rr.Points().Select(pt => new OpenCvSharp.Point((int)Math.Round(pt.X), (int)Math.Round(pt.Y))).ToArray();
                                        Cv2.Polylines(_destImage, new[] { boxPts }, true, new Scalar(255, 160, 0), 3, LineTypes.AntiAlias);
                                        var br = Cv2.BoundingRect(boxPts);
                                        string bLabel = $"1D Barcode #{barcodeCount} ({(int)longSide}x{(int)shortSide}px)";
                                        Cv2.Rectangle(_destImage, new OpenCvSharp.Rect(br.X, Math.Max(0, br.Y - 26), Math.Min(_destImage.Width - br.X, bLabel.Length * 9 + 10), 24), new Scalar(210, 120, 0), -1);
                                        Cv2.PutText(_destImage, bLabel, new OpenCvSharp.Point(br.X + 5, Math.Max(18, br.Y - 8)), HersheyFonts.HersheySimplex, 0.50, Scalar.White, 1, LineTypes.AntiAlias);
                                    }
                                }

                                string qrSummary = string.IsNullOrEmpty(decodedQr) ? "None" : $"\"{decodedQr}\"";
                                resultMessage += $": QR={qrSummary}, 1D Barcodes={barcodeCount} ({qrParams.Mode})";
                            }
                        }
                        break;

                    case "Average Hash Matching":
                        {
                            if (parameters is AverageHashParams hashParams)
                            {
                                using Mat srcBgr = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));

                                int hs = hashParams.HashSize;
                                int totalBits = hs * hs;
                                bool useDHash = hashParams.Mode == ImageHashModeOption.DifferenceHash_dHash;

                                bool[] ComputeHashBits(Mat imgBgr, out Mat smallGray)
                                {
                                    using Mat gray = new Mat();
                                    Cv2.CvtColor(imgBgr, gray, ColorConversionCodes.BGR2GRAY);
                                    bool[] bits = new bool[hs * hs];
                                    if (useDHash)
                                    {
                                        smallGray = new Mat();
                                        Cv2.Resize(gray, smallGray, new OpenCvSharp.Size(hs + 1, hs), 0, 0, InterpolationFlags.Area);
                                        int idx = 0;
                                        for (int y = 0; y < hs; y++)
                                            for (int x = 0; x < hs; x++)
                                                bits[idx++] = smallGray.At<byte>(y, x + 1) > smallGray.At<byte>(y, x);
                                    }
                                    else
                                    {
                                        smallGray = new Mat();
                                        Cv2.Resize(gray, smallGray, new OpenCvSharp.Size(hs, hs), 0, 0, InterpolationFlags.Area);
                                        double meanVal = Cv2.Mean(smallGray).Val0;
                                        int idx = 0;
                                        for (int y = 0; y < hs; y++)
                                            for (int x = 0; x < hs; x++)
                                                bits[idx++] = smallGray.At<byte>(y, x) >= meanVal;
                                    }
                                    return bits;
                                }

                                int HammingDist(bool[] a, bool[] b)
                                {
                                    int d = 0;
                                    for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) d++;
                                    return d;
                                }

                                string BitsToHex(bool[] bits)
                                {
                                    var sb = new System.Text.StringBuilder();
                                    for (int i = 0; i < Math.Min(64, bits.Length); i += 4)
                                    {
                                        int v = (bits[i] ? 8 : 0) | (bits[i + 1] ? 4 : 0) | (bits[i + 2] ? 2 : 0) | (bits[i + 3] ? 1 : 0);
                                        sb.Append(v.ToString("X"));
                                    }
                                    return sb.ToString();
                                }

                                bool[] queryBits = ComputeHashBits(srcBgr, out Mat querySmall);
                                string queryHex = BitsToHex(queryBits);

                                if (hashParams.Mode == ImageHashModeOption.HashFingerprintView)
                                {
                                    // 좌: 원본, 중: 8x8/16x16 축소 그레이스케일, 우: 이진 해시 비트맵 확대 시각화
                                    int cell = 240;
                                    _destImage = new Mat(310, cell * 3 + 40, MatType.CV_8UC3, new Scalar(28, 32, 38));

                                    using Mat qResized = new Mat();
                                    Cv2.Resize(srcBgr, qResized, new OpenCvSharp.Size(cell, cell));
                                    qResized.CopyTo(new Mat(_destImage, new OpenCvSharp.Rect(10, 48, cell, cell)));
                                    Cv2.PutText(_destImage, "1. Query Image", new OpenCvSharp.Point(16, 32), HersheyFonts.HersheySimplex, 0.58, Scalar.White, 1, LineTypes.AntiAlias);

                                    using Mat smallShow = new Mat();
                                    Cv2.Resize(querySmall, smallShow, new OpenCvSharp.Size(cell, cell), 0, 0, InterpolationFlags.Nearest);
                                    using Mat smallBgr = new Mat();
                                    Cv2.CvtColor(smallShow, smallBgr, ColorConversionCodes.GRAY2BGR);
                                    smallBgr.CopyTo(new Mat(_destImage, new OpenCvSharp.Rect(cell + 20, 48, cell, cell)));
                                    Cv2.PutText(_destImage, $"2. {hs}x{hs} Downsampled Gray", new OpenCvSharp.Point(cell + 24, 32), HersheyFonts.HersheySimplex, 0.55, new Scalar(120, 220, 255), 1, LineTypes.AntiAlias);

                                    using Mat bitMat = new Mat(hs, hs, MatType.CV_8UC1);
                                    for (int y = 0; y < hs; y++)
                                        for (int x = 0; x < hs; x++)
                                            bitMat.Set(y, x, queryBits[y * hs + x] ? (byte)255 : (byte)0);
                                    using Mat bitShow = new Mat();
                                    Cv2.Resize(bitMat, bitShow, new OpenCvSharp.Size(cell, cell), 0, 0, InterpolationFlags.Nearest);
                                    using Mat bitBgr = new Mat();
                                    Cv2.CvtColor(bitShow, bitBgr, ColorConversionCodes.GRAY2BGR);
                                    bitBgr.CopyTo(new Mat(_destImage, new OpenCvSharp.Rect(cell * 2 + 30, 48, cell, cell)));
                                    Cv2.PutText(_destImage, $"3. {totalBits}-bit Hash ({queryHex})", new OpenCvSharp.Point(cell * 2 + 32, 32), HersheyFonts.HersheySimplex, 0.46, new Scalar(80, 240, 120), 1, LineTypes.AntiAlias);

                                    querySmall.Dispose();
                                    resultMessage += $": aHash {hs}x{hs} ({totalBits}-bit) Hex=0x{queryHex}";
                                }
                                else
                                {
                                    // 비교 후보 4종 로드(폴더 지정 시) 또는 실시간 변형 후보 4종 생성
                                    var candidates = new List<(string Label, Mat Img)>();
                                    if (!string.IsNullOrWhiteSpace(hashParams.CompareFolder) && Directory.Exists(hashParams.CompareFolder))
                                    {
                                        foreach (var f in Directory.GetFiles(hashParams.CompareFolder).Where(x => x.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)).OrderBy(x => x).Take(4))
                                        {
                                            Mat m = Cv2.ImRead(f, ImreadModes.Color);
                                            if (!m.Empty()) candidates.Add((Path.GetFileNameWithoutExtension(f), m));
                                        }
                                    }

                                    if (candidates.Count == 0)
                                    {
                                        // 1) 밝기/대비 변경 + 리사이즈 복원 (동일 이미지)
                                        Mat c1 = new Mat();
                                        srcBgr.ConvertTo(c1, -1, 1.15, 18);
                                        Cv2.GaussianBlur(c1, c1, new OpenCvSharp.Size(5, 5), 1.2);
                                        candidates.Add(("Bright+Blur (Same)", c1));

                                        // 2) 소폭 크롭 후 리사이즈 (거의 동일)
                                        Mat c2 = new Mat(srcBgr, new OpenCvSharp.Rect(srcBgr.Width / 20, srcBgr.Height / 20, srcBgr.Width * 9 / 10, srcBgr.Height * 9 / 10)).Clone();
                                        candidates.Add(("Cropped 90% (Similar)", c2));

                                        // 3) 좌우 반전 (구조 반전)
                                        Mat c3 = new Mat();
                                        Cv2.Flip(srcBgr, c3, FlipMode.Y);
                                        candidates.Add(("Flipped-H (Mirrored)", c3));

                                        // 4) 90도 회전 + 색반전 (전혀 다른 패턴)
                                        Mat c4 = new Mat();
                                        Cv2.Rotate(srcBgr, c4, RotateFlags.Rotate90Clockwise);
                                        Cv2.BitwiseNot(c4, c4);
                                        candidates.Add(("Rot90+Invert (Different)", c4));
                                    }

                                    // 2x2 비교 대시보드 렌더링
                                    int cw = 350, ch = 220;
                                    _destImage = new Mat(ch * 2 + 50, cw * 2 + 30, MatType.CV_8UC3, new Scalar(24, 28, 34));
                                    string algoTag = useDHash ? "dHash" : "aHash";
                                    Cv2.PutText(_destImage, $"Query {algoTag} ({hs}x{hs}={totalBits}bit): 0x{queryHex}  |  Match Thr <= {hashParams.MaxHammingDistance}", new OpenCvSharp.Point(15, 28), HersheyFonts.HersheySimplex, 0.56, new Scalar(220, 235, 250), 1, LineTypes.AntiAlias);

                                    int matchCount = 0;
                                    int bestDist = int.MaxValue;
                                    for (int i = 0; i < candidates.Count && i < 4; i++)
                                    {
                                        var (label, cImg) = candidates[i];
                                        bool[] cBits = ComputeHashBits(cImg, out Mat cSmall);
                                        cSmall.Dispose();
                                        int dist = HammingDist(queryBits, cBits);
                                        double sim = (1.0 - (double)dist / totalBits) * 100.0;
                                        bool isMatch = dist <= hashParams.MaxHammingDistance;
                                        if (isMatch) matchCount++;
                                        if (dist < bestDist) bestDist = dist;

                                        int gx = (i % 2) * (cw + 10) + 10;
                                        int gy = (i / 2) * (ch + 10) + 42;
                                        using Mat thumb = new Mat();
                                        Cv2.Resize(cImg, thumb, new OpenCvSharp.Size(cw, ch - 38));
                                        thumb.CopyTo(new Mat(_destImage, new OpenCvSharp.Rect(gx, gy + 34, cw, ch - 38)));

                                        Scalar badgeCol = isMatch ? new Scalar(40, 190, 70) : new Scalar(50, 70, 210);
                                        Cv2.Rectangle(_destImage, new OpenCvSharp.Rect(gx, gy, cw, 32), badgeCol, -1);
                                        Cv2.Rectangle(_destImage, new OpenCvSharp.Rect(gx, gy, cw, ch - 4), badgeCol, 2);
                                        string status = isMatch ? "MATCH" : "DIFF";
                                        Cv2.PutText(_destImage, $"{label} | d={dist}/{totalBits} ({sim:F1}%) [{status}]", new OpenCvSharp.Point(gx + 6, gy + 21), HersheyFonts.HersheySimplex, 0.41, Scalar.White, 1, LineTypes.AntiAlias);
                                        cImg.Dispose();
                                    }

                                    querySmall.Dispose();
                                    resultMessage += $": {algoTag} ({totalBits}bit) Matches={matchCount}/4, BestDist={bestDist} (Thr<={hashParams.MaxHammingDistance})";
                                }
                            }
                        }
                        break;

                    case "SimpleBlob & Feature2D (GFTT/AKAZE)":
                        {
                            if (parameters is SimpleBlobFeatureParams bfParams)
                            {
                                using Mat srcBgr = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));
                                using Mat gray = new Mat();
                                Cv2.CvtColor(srcBgr, gray, ColorConversionCodes.BGR2GRAY);
                                _destImage = srcBgr.Clone();

                                var sw = System.Diagnostics.Stopwatch.StartNew();
                                if (bfParams.Mode == BlobFeatureModeOption.SimpleBlob_AllFiltered)
                                {
                                    var bp = new SimpleBlobDetector.Params
                                    {
                                        MinThreshold = 20,
                                        MaxThreshold = 220,
                                        ThresholdStep = 10,
                                        FilterByColor = true,
                                        BlobColor = 0, // 어두운 블롭 검출
                                        FilterByArea = true,
                                        MinArea = bfParams.MinArea,
                                        MaxArea = 50000,
                                        FilterByCircularity = bfParams.MinCircularity > 0.01f,
                                        MinCircularity = bfParams.MinCircularity,
                                        FilterByConvexity = bfParams.MinConvexity > 0.01f,
                                        MinConvexity = bfParams.MinConvexity,
                                        FilterByInertia = bfParams.MinInertiaRatio > 0.01f,
                                        MinInertiaRatio = bfParams.MinInertiaRatio
                                    };
                                    using var detector = SimpleBlobDetector.Create(bp);
                                    KeyPoint[] kps = detector.Detect(gray);
                                    sw.Stop();

                                    Cv2.DrawKeypoints(srcBgr, kps, _destImage, new Scalar(30, 220, 60), DrawMatchesFlags.DrawRichKeypoints);
                                    int idx = 1;
                                    foreach (var kp in kps)
                                    {
                                        Cv2.Circle(_destImage, new OpenCvSharp.Point((int)kp.Pt.X, (int)kp.Pt.Y), 3, new Scalar(0, 80, 255), -1, LineTypes.AntiAlias);
                                        Cv2.PutText(_destImage, $"#{idx++} D={kp.Size:F1}", new OpenCvSharp.Point((int)kp.Pt.X - 24, (int)(kp.Pt.Y - kp.Size * 0.5f - 6)), HersheyFonts.HersheySimplex, 0.42, new Scalar(0, 140, 255), 1, LineTypes.AntiAlias);
                                    }
                                    resultMessage += $": SimpleBlobDetector Found={kps.Length} Blobs (Circ>={bfParams.MinCircularity:F2}, Conv>={bfParams.MinConvexity:F2}, Iner>={bfParams.MinInertiaRatio:F2}, {sw.Elapsed.TotalMilliseconds:F1}ms)";
                                }
                                else if (bfParams.Mode == BlobFeatureModeOption.GFTTDetector_Corners)
                                {
                                    using var gftt = GFTTDetector.Create(maxCorners: bfParams.MaxCorners, qualityLevel: 0.02, minDistance: 10, blockSize: 5);
                                    KeyPoint[] kps = gftt.Detect(gray);
                                    sw.Stop();
                                    Cv2.DrawKeypoints(srcBgr, kps, _destImage, new Scalar(255, 160, 0), DrawMatchesFlags.Default);
                                    resultMessage += $": GFTTDetector (Feature2D) Detected={kps.Length} Corners ({sw.Elapsed.TotalMilliseconds:F1}ms)";
                                }
                                else
                                {
                                    using var akaze = AKAZE.Create();
                                    using Mat desc = new Mat();
                                    akaze.DetectAndCompute(gray, null, out KeyPoint[] kps, desc);
                                    sw.Stop();
                                    Cv2.DrawKeypoints(srcBgr, kps, _destImage, new Scalar(220, 80, 255), DrawMatchesFlags.DrawRichKeypoints);
                                    resultMessage += $": AKAZE (Patent-Free SURF Alt) Keypoints={kps.Length}, Desc={desc.Rows}x{desc.Cols} ({sw.Elapsed.TotalMilliseconds:F1}ms)";
                                }
                            }
                        }
                        break;

                    case "Panorama Stitching":
                        {
                            if (parameters is PanoramaStitchingParams panoParams)
                            {
                                using Mat leftBgr = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));

                                Mat rightBgr;
                                if (!string.IsNullOrWhiteSpace(panoParams.RightImagePath) && File.Exists(panoParams.RightImagePath))
                                {
                                    rightBgr = Cv2.ImRead(panoParams.RightImagePath, ImreadModes.Color);
                                }
                                else
                                {
                                    // 우측 이미지 미지정 시 입력 이미지 우측 65%를 추출해 자동 데모
                                    int rx = (int)(leftBgr.Width * 0.35);
                                    rightBgr = new Mat(leftBgr, new OpenCvSharp.Rect(rx, 0, leftBgr.Width - rx, leftBgr.Height)).Clone();
                                }

                                using (rightBgr)
                                {
                                    var sw = System.Diagnostics.Stopwatch.StartNew();
                                    if (panoParams.Mode == PanoramaModeOption.OpenCvStitcherApi)
                                    {
                                        using var stitcher = Stitcher.Create(Stitcher.Mode.Panorama);
                                        using Mat pano = new Mat();
                                        var status = stitcher.Stitch(new[] { leftBgr, rightBgr }, pano);
                                        sw.Stop();
                                        if (status == Stitcher.Status.OK && !pano.Empty())
                                        {
                                            _destImage = pano.Clone();
                                            resultMessage += $": OpenCV Stitcher API OK -> {_destImage.Width}x{_destImage.Height} ({sw.Elapsed.TotalMilliseconds:F1}ms)";
                                        }
                                        else
                                        {
                                            _destImage = leftBgr.Clone();
                                            resultMessage += $": OpenCV Stitcher API Status={status}";
                                        }
                                    }
                                    else
                                    {
                                        using Mat grayL = new Mat();
                                        using Mat grayR = new Mat();
                                        Cv2.CvtColor(leftBgr, grayL, ColorConversionCodes.BGR2GRAY);
                                        Cv2.CvtColor(rightBgr, grayR, ColorConversionCodes.BGR2GRAY);

                                        using var sift = OpenCvSharp.Features2D.SIFT.Create(800);
                                        using Mat descL = new Mat();
                                        using Mat descR = new Mat();
                                        sift.DetectAndCompute(grayL, null, out KeyPoint[] kpL, descL);
                                        sift.DetectAndCompute(grayR, null, out KeyPoint[] kpR, descR);

                                        using var matcher = new BFMatcher(NormTypes.L2);
                                        DMatch[][] knn = matcher.KnnMatch(descR, descL, 2);
                                        var good = new List<DMatch>();
                                        foreach (var m in knn)
                                        {
                                            if (m.Length >= 2 && m[0].Distance < panoParams.RatioThreshold * m[1].Distance)
                                                good.Add(m[0]);
                                        }

                                        if (good.Count >= 4)
                                        {
                                            var ptsR = good.Select(m => kpR[m.QueryIdx].Pt).ToArray();
                                            var ptsL = good.Select(m => kpL[m.TrainIdx].Pt).ToArray();
                                            using var inlierMask = new Mat();
                                            using var H = Cv2.FindHomography(InputArray.Create(ptsR), InputArray.Create(ptsL), HomographyMethods.Ransac, 4.0, inlierMask);

                                            int inliers = Cv2.CountNonZero(inlierMask);
                                            if (panoParams.Mode == PanoramaModeOption.ShowFeatureMatches)
                                            {
                                                var inlierMatches = new List<DMatch>();
                                                for (int i = 0; i < good.Count; i++)
                                                    if (inlierMask.At<byte>(i, 0) != 0) inlierMatches.Add(good[i]);
                                                _destImage = new Mat();
                                                Cv2.DrawMatches(rightBgr, kpR, leftBgr, kpL, inlierMatches, _destImage, new Scalar(40, 230, 80), Scalar.All(-1), null, DrawMatchesFlags.NotDrawSinglePoints);
                                                sw.Stop();
                                                resultMessage += $": Panorama SIFT RANSAC Inliers={inliers}/{good.Count} ({sw.Elapsed.TotalMilliseconds:F1}ms)";
                                            }
                                            else
                                            {
                                                // 우측 이미지를 좌측 좌표계로 원근 투영 후 선형 페더 블렌딩
                                                int outW = leftBgr.Width + rightBgr.Width;
                                                int outH = Math.Max(leftBgr.Height, rightBgr.Height);
                                                using Mat warpedR = new Mat();
                                                Cv2.WarpPerspective(rightBgr, warpedR, H, new OpenCvSharp.Size(outW, outH));

                                                Mat canvas = warpedR.Clone();
                                                int blendW = Math.Min(panoParams.FeatherBlendWidth, leftBgr.Width / 2);
                                                int solidW = leftBgr.Width - blendW;
                                                leftBgr[new OpenCvSharp.Rect(0, 0, solidW, leftBgr.Height)].CopyTo(canvas[new OpenCvSharp.Rect(0, 0, solidW, leftBgr.Height)]);

                                                // 이음새 경계 구간 선형 알파 블렌딩 (Feather Blending)
                                                for (int x = solidW; x < leftBgr.Width; x++)
                                                {
                                                    double alpha = blendW > 0 ? 1.0 - (double)(x - solidW) / blendW : 1.0;
                                                    for (int y = 0; y < leftBgr.Height; y++)
                                                    {
                                                        Vec3b pL = leftBgr.At<Vec3b>(y, x);
                                                        Vec3b pR = warpedR.At<Vec3b>(y, x);
                                                        if (pR.Item0 == 0 && pR.Item1 == 0 && pR.Item2 == 0)
                                                            canvas.Set(y, x, pL);
                                                        else
                                                            canvas.Set(y, x, new Vec3b(
                                                                (byte)(pL.Item0 * alpha + pR.Item0 * (1.0 - alpha)),
                                                                (byte)(pL.Item1 * alpha + pR.Item1 * (1.0 - alpha)),
                                                                (byte)(pL.Item2 * alpha + pR.Item2 * (1.0 - alpha))));
                                                    }
                                                }

                                                // 우측 검은 여백 자동 크롭
                                                using Mat cGray = new Mat();
                                                Cv2.CvtColor(canvas, cGray, ColorConversionCodes.BGR2GRAY);
                                                int maxX = leftBgr.Width;
                                                for (int x = outW - 1; x >= leftBgr.Width; x--)
                                                {
                                                    if (Cv2.CountNonZero(cGray.Col(x)) > outH / 4) { maxX = x + 1; break; }
                                                }
                                                _destImage = new Mat(canvas, new OpenCvSharp.Rect(0, 0, Math.Min(maxX, outW), outH)).Clone();
                                                canvas.Dispose();
                                                sw.Stop();
                                                resultMessage += $": Panorama Homography+Feather -> {_destImage.Width}x{_destImage.Height} (Inliers={inliers}, {sw.Elapsed.TotalMilliseconds:F1}ms)";
                                            }
                                        }
                                        else
                                        {
                                            _destImage = leftBgr.Clone();
                                            resultMessage += $": Panorama Failed (Good Matches={good.Count} < 4)";
                                        }
                                    }
                                }
                            }
                        }
                        break;

                    case "Video Background Subtraction (MOG2/KNN)":
                        {
                            if (parameters is BgSubtractionParams bgParams)
                            {
                                using Mat bgBase = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));

                                int w = bgBase.Width, h = bgBase.Height;
                                using BackgroundSubtractor subtractor = bgParams.Mode == BgSubModeOption.KNN_ForegroundAndBox
                                    ? BackgroundSubtractorKNN.Create(bgParams.History, bgParams.VarThreshold * 16.0, bgParams.DetectShadows)
                                    : BackgroundSubtractorMOG2.Create(bgParams.History, bgParams.VarThreshold, bgParams.DetectShadows);

                                using Mat fgMask = new Mat();
                                Mat lastFrame = bgBase.Clone();
                                var sw = System.Diagnostics.Stopwatch.StartNew();

                                // 30프레임 연속 영상 시퀀스 생성: 1~15프레임 정적 배경 학습 + 16~30프레임 이동 객체 2대(그림자 포함)
                                int totalFrames = 30;
                                for (int f = 0; f < totalFrames; f++)
                                {
                                    lastFrame.Dispose();
                                    lastFrame = bgBase.Clone();
                                    if (f >= 12)
                                    {
                                        double t = (f - 12) / 18.0;
                                        // 객체 1: 좌->우 이동하는 파란색 AGV + 하단 반투명 그림자
                                        int x1 = (int)(w * (0.12 + 0.58 * t));
                                        int y1 = (int)(h * 0.34);
                                        var sh1 = new OpenCvSharp.Rect(Math.Clamp(x1 + 10, 0, w - 70), Math.Clamp(y1 + 42, 0, h - 22), 70, 20);
                                        using (var roi = new Mat(lastFrame, sh1)) roi.ConvertTo(roi, -1, 0.55, 0);
                                        Cv2.Rectangle(lastFrame, new OpenCvSharp.Rect(x1, y1, 70, 44), new Scalar(210, 120, 30), -1);
                                        Cv2.Rectangle(lastFrame, new OpenCvSharp.Rect(x1 + 8, y1 + 8, 54, 18), new Scalar(245, 220, 160), -1);

                                        // 객체 2: 우->좌 이동하는 주황색 패키지 + 그림자
                                        int x2 = (int)(w * (0.78 - 0.50 * t));
                                        int y2 = (int)(h * 0.64);
                                        var sh2 = new OpenCvSharp.Rect(Math.Clamp(x2 - 8, 0, w - 58), Math.Clamp(y2 + 44, 0, h - 18), 58, 18);
                                        using (var roi = new Mat(lastFrame, sh2)) roi.ConvertTo(roi, -1, 0.55, 0);
                                        Cv2.Circle(lastFrame, new OpenCvSharp.Point(x2 + 28, y2 + 24), 24, new Scalar(30, 110, 235), -1, LineTypes.AntiAlias);
                                        Cv2.Circle(lastFrame, new OpenCvSharp.Point(x2 + 28, y2 + 24), 10, new Scalar(180, 230, 255), -1, LineTypes.AntiAlias);
                                    }
                                    subtractor.Apply(lastFrame, fgMask);
                                }
                                sw.Stop();

                                // 그림자(127)와 순수 전경(255) 픽셀 분리 계측
                                using Mat pureFg = new Mat();
                                Cv2.Threshold(fgMask, pureFg, 200, 255, ThresholdTypes.Binary);
                                using Mat shadowOnly = new Mat();
                                Cv2.InRange(fgMask, new Scalar(100), new Scalar(150), shadowOnly);
                                int fgPx = Cv2.CountNonZero(pureFg);
                                int shPx = Cv2.CountNonZero(shadowOnly);

                                if (bgParams.Mode == BgSubModeOption.ForegroundMaskOnly)
                                {
                                    _destImage = new Mat();
                                    Cv2.CvtColor(fgMask, _destImage, ColorConversionCodes.GRAY2BGR);
                                    Cv2.PutText(_destImage, $"3-Level Mask: White=FG({fgPx}px), Gray=Shadow({shPx}px)", new OpenCvSharp.Point(14, 28), HersheyFonts.HersheySimplex, 0.58, new Scalar(80, 230, 255), 2, LineTypes.AntiAlias);
                                    resultMessage += $": BgSub Mask (30f, {sw.Elapsed.TotalMilliseconds:F1}ms) FG={fgPx}px, Shadow={shPx}px";
                                }
                                else
                                {
                                    using Mat cleanFg = new Mat();
                                    using Mat k = Cv2.GetStructuringElement(MorphShapes.Ellipse, new OpenCvSharp.Size(5, 5));
                                    Cv2.MorphologyEx(pureFg, cleanFg, MorphTypes.Open, k);
                                    Cv2.MorphologyEx(cleanFg, cleanFg, MorphTypes.Close, k);

                                    Cv2.FindContours(cleanFg, out OpenCvSharp.Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
                                    _destImage = lastFrame.Clone();
                                    int objCount = 0;
                                    foreach (var c in contours)
                                    {
                                        double area = Cv2.ContourArea(c);
                                        if (area < bgParams.MinObjectArea) continue;
                                        objCount++;
                                        var br = Cv2.BoundingRect(c);
                                        Cv2.Rectangle(_destImage, br, new Scalar(40, 235, 60), 2);
                                        Cv2.PutText(_destImage, $"Moving #{objCount} ({area:F0}px2)", new OpenCvSharp.Point(br.X, Math.Max(18, br.Y - 6)), HersheyFonts.HersheySimplex, 0.50, new Scalar(40, 235, 60), 2, LineTypes.AntiAlias);
                                    }
                                    // 우측 하단 전경 마스크 PIP 오버레이
                                    int pw = 180, ph = 115;
                                    if (w > pw + 20 && h > ph + 30)
                                    {
                                        using Mat mSmall = new Mat();
                                        Cv2.Resize(fgMask, mSmall, new OpenCvSharp.Size(pw, ph));
                                        using Mat mBgr = new Mat();
                                        Cv2.CvtColor(mSmall, mBgr, ColorConversionCodes.GRAY2BGR);
                                        int px = w - pw - 12, py = h - ph - 12;
                                        Cv2.Rectangle(_destImage, new OpenCvSharp.Rect(px - 2, py - 18, pw + 4, ph + 20), new Scalar(30, 35, 42), -1);
                                        Cv2.PutText(_destImage, "FG+Shadow Mask", new OpenCvSharp.Point(px + 4, py - 4), HersheyFonts.HersheySimplex, 0.42, new Scalar(120, 240, 140), 1, LineTypes.AntiAlias);
                                        mBgr.CopyTo(new Mat(_destImage, new OpenCvSharp.Rect(px, py, pw, ph)));
                                    }
                                    string algoName = bgParams.Mode == BgSubModeOption.KNN_ForegroundAndBox ? "KNN" : "MOG2";
                                    resultMessage += $": BgSub {algoName} (30f, {sw.Elapsed.TotalMilliseconds:F1}ms) Objects={objCount}, FG={fgPx}px, Shadow={shPx}px";
                                }
                                lastFrame.Dispose();
                            }
                        }
                        break;

                    case "Optical Flow (LK / Farneback)":
                        {
                            if (parameters is OpticalFlowParams ofParams)
                            {
                                using Mat bgBase = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));
                                int w = bgBase.Width, h = bgBase.Height;

                                // 텍스처가 풍부한 이동 셔틀 2대(상단 우향, 하단 좌향)를 포함하는 16프레임 시퀀스 생성 함수
                                Mat RenderFlowFrame(int f)
                                {
                                    Mat frame = bgBase.Clone();
                                    int x1 = 90 + f * 16;
                                    int y1 = (int)(h * 0.28 + Math.Sin(f * 0.25) * 20);
                                    Cv2.Rectangle(frame, new OpenCvSharp.Rect(x1, y1, 90, 56), new Scalar(35, 95, 210), -1);
                                    for (int r = 0; r < 3; r++)
                                        for (int c = 0; c < 4; c++)
                                            if ((r + c) % 2 == 0)
                                                Cv2.Rectangle(frame, new OpenCvSharp.Rect(x1 + 9 + c * 18, y1 + 8 + r * 14, 14, 10), new Scalar(240, 245, 250), -1);

                                    int x2 = w - 180 - f * 14;
                                    int y2 = (int)(h * 0.64 - Math.Sin(f * 0.22) * 18);
                                    Cv2.Rectangle(frame, new OpenCvSharp.Rect(x2, y2, 86, 54), new Scalar(200, 110, 30), -1);
                                    for (int r = 0; r < 3; r++)
                                        for (int c = 0; c < 4; c++)
                                            if ((r + c) % 2 == 1)
                                                Cv2.Rectangle(frame, new OpenCvSharp.Rect(x2 + 8 + c * 18, y2 + 7 + r * 14, 14, 10), new Scalar(235, 245, 255), -1);
                                    return frame;
                                }

                                var sw = System.Diagnostics.Stopwatch.StartNew();
                                if (ofParams.Mode == OpticalFlowModeOption.LucasKanade_SparseTracks)
                                {
                                    using Mat f0 = RenderFlowFrame(0);
                                    using Mat prevGray = new Mat();
                                    Cv2.CvtColor(f0, prevGray, ColorConversionCodes.BGR2GRAY);

                                    Point2f[] prevPts = Cv2.GoodFeaturesToTrack(prevGray, ofParams.MaxCorners, 0.05, 8, null, 5, false, 0.04);
                                    var trails = prevPts.Select(pt => new List<Point2f> { pt }).ToList();

                                    Mat curFrame = f0.Clone();
                                    for (int f = 1; f < 16; f++)
                                    {
                                        curFrame.Dispose();
                                        curFrame = RenderFlowFrame(f);
                                        using Mat curGray = new Mat();
                                        Cv2.CvtColor(curFrame, curGray, ColorConversionCodes.BGR2GRAY);

                                        Point2f[] nextPts = Array.Empty<Point2f>();
                                        Cv2.CalcOpticalFlowPyrLK(prevGray, curGray, prevPts, ref nextPts, out byte[] status, out float[] err,
                                            new OpenCvSharp.Size(ofParams.WinSize, ofParams.WinSize), 3,
                                            new TermCriteria(CriteriaTypes.Eps | CriteriaTypes.MaxIter, 20, 0.03));

                                        for (int i = 0; i < prevPts.Length; i++)
                                        {
                                            if (status[i] == 1 && nextPts[i].X >= 0 && nextPts[i].X < w && nextPts[i].Y >= 0 && nextPts[i].Y < h)
                                                trails[i].Add(nextPts[i]);
                                        }
                                        prevPts = nextPts;
                                        curGray.CopyTo(prevGray);
                                    }
                                    sw.Stop();

                                    _destImage = curFrame.Clone();
                                    curFrame.Dispose();
                                    int movingTracks = 0;
                                    double totalDisp = 0;
                                    foreach (var tr in trails)
                                    {
                                        if (tr.Count < 2) continue;
                                        double dxT = tr[^1].X - tr[0].X, dyT = tr[^1].Y - tr[0].Y;
                                        double disp = Math.Sqrt(dxT * dxT + dyT * dyT);
                                        if (disp < 5.0) continue; // 정적 배경 코너 제외
                                        movingTracks++;
                                        totalDisp += disp;
                                        bool goingRight = tr[^1].X > tr[0].X;
                                        Scalar col = goingRight ? new Scalar(40, 235, 80) : new Scalar(50, 180, 255);
                                        for (int k = 1; k < tr.Count; k++)
                                            Cv2.Line(_destImage, new OpenCvSharp.Point((int)tr[k - 1].X, (int)tr[k - 1].Y), new OpenCvSharp.Point((int)tr[k].X, (int)tr[k].Y), col, 2, LineTypes.AntiAlias);
                                        Cv2.Circle(_destImage, new OpenCvSharp.Point((int)tr[^1].X, (int)tr[^1].Y), 4, new Scalar(0, 60, 255), -1, LineTypes.AntiAlias);
                                    }
                                    double avgSpeed = movingTracks > 0 ? (totalDisp / movingTracks) / 15.0 : 0;
                                    resultMessage += $": Lucas-Kanade (16f, {sw.Elapsed.TotalMilliseconds:F1}ms) MovingTracks={movingTracks}, AvgSpeed={avgSpeed:F2}px/f";
                                }
                                else
                                {
                                    // 밀집 옵티컬 플로우 (Farneback: 프레임 14 -> 15)
                                    using Mat fPrev = RenderFlowFrame(14);
                                    using Mat fCurr = RenderFlowFrame(15);
                                    using Mat gPrev = new Mat();
                                    using Mat gCurr = new Mat();
                                    Cv2.CvtColor(fPrev, gPrev, ColorConversionCodes.BGR2GRAY);
                                    Cv2.CvtColor(fCurr, gCurr, ColorConversionCodes.BGR2GRAY);

                                    using Mat flow = new Mat();
                                    Cv2.CalcOpticalFlowFarneback(gPrev, gCurr, flow, 0.5, 3, 15, 3, 5, 1.2, OpticalFlowFlags.None);
                                    sw.Stop();

                                    if (ofParams.Mode == OpticalFlowModeOption.Farneback_DenseHsvFlow)
                                    {
                                        Mat[] flowCh = Cv2.Split(flow);
                                        using Mat mag = new Mat();
                                        using Mat ang = new Mat();
                                        Cv2.CartToPolar(flowCh[0], flowCh[1], mag, ang, true);
                                        using Mat hsv = new Mat(h, w, MatType.CV_8UC3);
                                        using Mat hCh = new Mat();
                                        using Mat sCh = new Mat(h, w, MatType.CV_8UC1, new Scalar(255));
                                        using Mat vCh = new Mat();
                                        ang.ConvertTo(hCh, MatType.CV_8UC1, 0.5);
                                        Cv2.Normalize(mag, vCh, 0, 255, NormTypes.MinMax, (int)MatType.CV_8UC1);
                                        Cv2.Merge(new[] { hCh, sCh, vCh }, hsv);
                                        _destImage = new Mat();
                                        Cv2.CvtColor(hsv, _destImage, ColorConversionCodes.HSV2BGR);
                                        Cv2.PutText(_destImage, "Farneback Dense Flow: Hue=Direction, Value=Speed", new OpenCvSharp.Point(14, 28), HersheyFonts.HersheySimplex, 0.58, Scalar.White, 2, LineTypes.AntiAlias);
                                        flowCh[0].Dispose(); flowCh[1].Dispose();
                                        Cv2.MinMaxLoc(mag, out _, out double maxSpeed);
                                        resultMessage += $": Farneback HSV ({sw.Elapsed.TotalMilliseconds:F1}ms) MaxSpeed={maxSpeed:F2}px/f";
                                    }
                                    else
                                    {
                                        _destImage = fCurr.Clone();
                                        int step = ofParams.FlowGridStep;
                                        int vecCount = 0;
                                        for (int y = step / 2; y < h; y += step)
                                        {
                                            for (int x = step / 2; x < w; x += step)
                                            {
                                                Vec2f v = flow.At<Vec2f>(y, x);
                                                double mag = Math.Sqrt(v.Item0 * v.Item0 + v.Item1 * v.Item1);
                                                if (mag < 1.5) continue;
                                                vecCount++;
                                                Scalar col = v.Item0 >= 0 ? new Scalar(40, 240, 80) : new Scalar(50, 200, 255);
                                                Cv2.ArrowedLine(_destImage, new OpenCvSharp.Point(x, y), new OpenCvSharp.Point((int)(x + v.Item0 * 2.2), (int)(y + v.Item1 * 2.2)), col, 2, LineTypes.AntiAlias, 0, 0.35);
                                            }
                                        }
                                        resultMessage += $": Farneback VectorField (Step={step}px, {sw.Elapsed.TotalMilliseconds:F1}ms) ActiveVectors={vecCount}";
                                    }
                                }
                            }
                        }
                        break;

                    case "MeanShift & CamShift Tracking":
                        {
                            if (parameters is MeanCamShiftParams mcParams)
                            {
                                using Mat bgBase = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));
                                int w = bgBase.Width, h = bgBase.Height;

                                // 22프레임 동안 이동 + 1.85배 확대 + 35도 회전하는 붉은색 타겟(배경 방해물 포함) 렌더링
                                Mat RenderShiftFrame(int f, out OpenCvSharp.Rect gtRect)
                                {
                                    Mat frame = bgBase.Clone();
                                    // 정적 방해물(파란색/초록색) 배치
                                    Cv2.Circle(frame, new OpenCvSharp.Point((int)(w * 0.30), (int)(h * 0.72)), 34, new Scalar(210, 120, 40), -1, LineTypes.AntiAlias);
                                    Cv2.Rectangle(frame, new OpenCvSharp.Rect((int)(w * 0.72), (int)(h * 0.22), 70, 50), new Scalar(60, 175, 70), -1);

                                    double t = f / 21.0;
                                    float cx = (float)(w * (0.16 + 0.56 * t));
                                    float cy = (float)(h * (0.32 + 0.24 * Math.Sin(t * Math.PI * 0.9)));
                                    float rw = (float)(56 * (1.0 + 0.85 * t));
                                    float rh = (float)(36 * (1.0 + 0.85 * t));
                                    float angle = (float)(38.0 * t);

                                    var rr = new RotatedRect(new Point2f(cx, cy), new Size2f(rw, rh), angle);
                                    var pts = rr.Points().Select(pt => new OpenCvSharp.Point((int)Math.Round(pt.X), (int)Math.Round(pt.Y))).ToArray();
                                    Cv2.FillConvexPoly(frame, pts, new Scalar(35, 50, 230), LineTypes.AntiAlias);
                                    Cv2.Ellipse(frame, rr, new Scalar(70, 95, 250), 2, LineTypes.AntiAlias);
                                    gtRect = Cv2.BoundingRect(pts);
                                    return frame;
                                }

                                // 1. 첫 프레임 ROI에서 타겟의 HSV Hue 히스토그램 모델 생성
                                using Mat f0 = RenderShiftFrame(0, out OpenCvSharp.Rect trackWin);
                                using Mat hsv0 = new Mat();
                                Cv2.CvtColor(f0, hsv0, ColorConversionCodes.BGR2HSV);
                                using Mat roiHsv = new Mat(hsv0, trackWin);
                                using Mat roiMask = new Mat();
                                Cv2.InRange(roiHsv, new Scalar(0, mcParams.MinSaturation, 40), new Scalar(180, 255, 255), roiMask);

                                using Mat roiHist = new Mat();
                                Cv2.CalcHist(new[] { roiHsv }, new[] { 0 }, roiMask, roiHist, 1, new[] { mcParams.HueBins }, new[] { new Rangef(0, 180) });
                                Cv2.Normalize(roiHist, roiHist, 0, 255, NormTypes.MinMax);

                                var termCrit = new TermCriteria(CriteriaTypes.Eps | CriteriaTypes.MaxIter, mcParams.MaxIterations, 1);
                                var trail = new List<OpenCvSharp.Point> { new OpenCvSharp.Point(trackWin.X + trackWin.Width / 2, trackWin.Y + trackWin.Height / 2) };
                                RotatedRect lastCamRect = new RotatedRect();
                                Mat lastFrame = f0.Clone();
                                Mat lastBackProj = new Mat();
                                var sw = System.Diagnostics.Stopwatch.StartNew();

                                for (int f = 1; f < 22; f++)
                                {
                                    lastFrame.Dispose();
                                    lastFrame = RenderShiftFrame(f, out _);
                                    using Mat hsv = new Mat();
                                    Cv2.CvtColor(lastFrame, hsv, ColorConversionCodes.BGR2HSV);
                                    Cv2.CalcBackProject(new[] { hsv }, new[] { 0 }, roiHist, lastBackProj, new[] { new Rangef(0, 180) });
                                    using Mat satMask = new Mat();
                                    Cv2.InRange(hsv, new Scalar(0, mcParams.MinSaturation, 40), new Scalar(180, 255, 255), satMask);
                                    Cv2.BitwiseAnd(lastBackProj, satMask, lastBackProj);

                                    if (mcParams.Mode == MeanCamShiftModeOption.MeanShift_FixedWindow)
                                    {
                                        Cv2.MeanShift(lastBackProj, ref trackWin, termCrit);
                                        trail.Add(new OpenCvSharp.Point(trackWin.X + trackWin.Width / 2, trackWin.Y + trackWin.Height / 2));
                                    }
                                    else
                                    {
                                        lastCamRect = Cv2.CamShift(lastBackProj, ref trackWin, termCrit);
                                        trail.Add(new OpenCvSharp.Point((int)lastCamRect.Center.X, (int)lastCamRect.Center.Y));
                                    }
                                }
                                sw.Stop();

                                if (mcParams.Mode == MeanCamShiftModeOption.BackProjectionProbMap)
                                {
                                    _destImage = new Mat();
                                    Cv2.ApplyColorMap(lastBackProj, _destImage, ColormapTypes.Jet);
                                    Cv2.PutText(_destImage, $"HSV Hue BackProjection Probability Map (Bins={mcParams.HueBins})", new OpenCvSharp.Point(14, 28), HersheyFonts.HersheySimplex, 0.56, Scalar.White, 2, LineTypes.AntiAlias);
                                    resultMessage += $": HSV BackProjection (22f, {sw.Elapsed.TotalMilliseconds:F1}ms) PeakProb=255";
                                }
                                else
                                {
                                    _destImage = lastFrame.Clone();
                                    for (int i = 1; i < trail.Count; i++)
                                        Cv2.Line(_destImage, trail[i - 1], trail[i], new Scalar(0, 235, 255), 2, LineTypes.AntiAlias);

                                    if (mcParams.Mode == MeanCamShiftModeOption.MeanShift_FixedWindow)
                                    {
                                        Cv2.Rectangle(_destImage, trackWin, new Scalar(40, 240, 60), 3);
                                        Cv2.PutText(_destImage, $"MeanShift Fixed ({trackWin.Width}x{trackWin.Height})", new OpenCvSharp.Point(trackWin.X - 20, Math.Max(22, trackWin.Y - 10)), HersheyFonts.HersheySimplex, 0.52, new Scalar(40, 240, 60), 2, LineTypes.AntiAlias);
                                        resultMessage += $": MeanShift Fixed (22f, {sw.Elapsed.TotalMilliseconds:F1}ms) Win={trackWin.Width}x{trackWin.Height}";
                                    }
                                    else
                                    {
                                        var cPts = lastCamRect.Points().Select(pt => new OpenCvSharp.Point((int)Math.Round(pt.X), (int)Math.Round(pt.Y))).ToArray();
                                        Cv2.Polylines(_destImage, new[] { cPts }, true, new Scalar(40, 240, 60), 3, LineTypes.AntiAlias);
                                        Cv2.Ellipse(_destImage, lastCamRect, new Scalar(255, 220, 0), 2, LineTypes.AntiAlias);
                                        Cv2.PutText(_destImage, $"CamShift ({lastCamRect.Size.Width:F0}x{lastCamRect.Size.Height:F0}, {lastCamRect.Angle:F1}deg)", new OpenCvSharp.Point((int)lastCamRect.Center.X - 85, Math.Max(22, (int)lastCamRect.Center.Y - 58)), HersheyFonts.HersheySimplex, 0.50, new Scalar(40, 240, 60), 2, LineTypes.AntiAlias);
                                        resultMessage += $": CamShift Adaptive (22f, {sw.Elapsed.TotalMilliseconds:F1}ms) Size={lastCamRect.Size.Width:F1}x{lastCamRect.Size.Height:F1}, Angle={lastCamRect.Angle:F1}deg";
                                    }
                                }
                                lastFrame.Dispose();
                                lastBackProj.Dispose();
                            }
                        }
                        break;

                    case "OpenCV Tracking API (CSRT/KCF/MIL)":
                        {
                            if (parameters is ObjectTrackerApiParams trkParams)
                            {
                                using Mat bgBase = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));
                                int w = bgBase.Width, h = bgBase.Height;
                                int frames = trkParams.TotalFrames;

                                Mat RenderTrackerFrame(int f, out OpenCvSharp.Rect gtBox)
                                {
                                    Mat frame = bgBase.Clone();
                                    double t = (double)f / Math.Max(1, frames - 1);
                                    int bw = (int)(84 * (1.0 + 0.18 * t));
                                    int bh = (int)(54 * (1.0 + 0.18 * t));
                                    int x = (int)(w * (0.08 + 0.68 * t));
                                    int y = (int)(h * (0.44 + 0.16 * Math.Sin(t * Math.PI * 1.4)));
                                    gtBox = new OpenCvSharp.Rect(x, y, bw, bh);

                                    // 풍부한 텍스처(HOG 특징)를 가진 이동 드론/셔틀 객체
                                    Cv2.Rectangle(frame, gtBox, new Scalar(45, 70, 190), -1);
                                    Cv2.Rectangle(frame, new OpenCvSharp.Rect(x + 8, y + 8, bw - 16, bh - 16), new Scalar(235, 240, 248), 2);
                                    Cv2.Line(frame, new OpenCvSharp.Point(x + 8, y + 8), new OpenCvSharp.Point(x + bw - 8, y + bh - 8), new Scalar(40, 220, 250), 2);
                                    Cv2.Line(frame, new OpenCvSharp.Point(x + bw - 8, y + 8), new OpenCvSharp.Point(x + 8, y + bh - 8), new Scalar(40, 220, 250), 2);
                                    Cv2.Circle(frame, new OpenCvSharp.Point(x + bw / 2, y + bh / 2), 10, new Scalar(220, 120, 30), -1, LineTypes.AntiAlias);

                                    // 부분 가려짐 테스트용 수직 기둥 장애물
                                    if (trkParams.SimulatePartialOcclusion)
                                    {
                                        int px = (int)(w * 0.48);
                                        Cv2.Rectangle(frame, new OpenCvSharp.Rect(px, 60, 26, h - 120), new Scalar(95, 102, 112), -1);
                                        Cv2.Rectangle(frame, new OpenCvSharp.Rect(px, 60, 26, h - 120), new Scalar(60, 65, 72), 2);
                                    }
                                    return frame;
                                }

                                using Tracker tracker = trkParams.TrackerType switch
                                {
                                    TrackerApiModeOption.Tracker_KCF => OpenCvSharp.Tracking.TrackerKCF.Create(),
                                    TrackerApiModeOption.Tracker_MIL => TrackerMIL.Create(),
                                    _ => OpenCvSharp.Tracking.TrackerCSRT.Create()
                                };

                                using Mat f0 = RenderTrackerFrame(0, out OpenCvSharp.Rect initBox);
                                tracker.Init(f0, initBox);
                                OpenCvSharp.Rect curBox = initBox;

                                var gtTrail = new List<OpenCvSharp.Point> { new OpenCvSharp.Point(initBox.X + initBox.Width / 2, initBox.Y + initBox.Height / 2) };
                                var trkTrail = new List<OpenCvSharp.Point> { new OpenCvSharp.Point(initBox.X + initBox.Width / 2, initBox.Y + initBox.Height / 2) };
                                int successFrames = 0;
                                double errSum = 0;
                                double lastIou = 0;
                                OpenCvSharp.Rect lastGt = initBox;
                                Mat lastFrame = f0.Clone();

                                var sw = System.Diagnostics.Stopwatch.StartNew();
                                for (int f = 1; f < frames; f++)
                                {
                                    lastFrame.Dispose();
                                    lastFrame = RenderTrackerFrame(f, out lastGt);
                                    gtTrail.Add(new OpenCvSharp.Point(lastGt.X + lastGt.Width / 2, lastGt.Y + lastGt.Height / 2));

                                    bool ok = tracker.Update(lastFrame, ref curBox);
                                    if (ok)
                                    {
                                        successFrames++;
                                        var tc = new OpenCvSharp.Point(curBox.X + curBox.Width / 2, curBox.Y + curBox.Height / 2);
                                        trkTrail.Add(tc);
                                        double dx = tc.X - (lastGt.X + lastGt.Width / 2.0);
                                        double dy = tc.Y - (lastGt.Y + lastGt.Height / 2.0);
                                        errSum += Math.Sqrt(dx * dx + dy * dy);
                                    }
                                }
                                sw.Stop();

                                // 최종 프레임 IoU 계산
                                OpenCvSharp.Rect inter = curBox.Intersect(lastGt);
                                double interArea = inter.Width > 0 && inter.Height > 0 ? inter.Width * inter.Height : 0;
                                double unionArea = curBox.Width * curBox.Height + lastGt.Width * lastGt.Height - interArea;
                                lastIou = unionArea > 0 ? interArea / unionArea : 0;

                                _destImage = lastFrame.Clone();
                                lastFrame.Dispose();

                                for (int i = 1; i < gtTrail.Count; i++)
                                    Cv2.Line(_destImage, gtTrail[i - 1], gtTrail[i], new Scalar(230, 210, 40), 2, LineTypes.AntiAlias);
                                for (int i = 1; i < trkTrail.Count; i++)
                                    Cv2.Line(_destImage, trkTrail[i - 1], trkTrail[i], new Scalar(40, 235, 60), 2, LineTypes.AntiAlias);

                                Cv2.Rectangle(_destImage, lastGt, new Scalar(230, 210, 40), 2);
                                Cv2.Rectangle(_destImage, curBox, new Scalar(40, 235, 60), 3);

                                double fps = (frames - 1) / Math.Max(0.001, sw.Elapsed.TotalSeconds);
                                double avgErr = successFrames > 0 ? errSum / successFrames : 0;
                                string tName = trkParams.TrackerType.ToString().Replace("Tracker_", "");
                                Cv2.PutText(_destImage, $"{tName} Tracker | FPS={fps:F1} | AvgErr={avgErr:F1}px | IoU={lastIou:F2}", new OpenCvSharp.Point(14, 28), HersheyFonts.HersheySimplex, 0.58, new Scalar(40, 235, 60), 2, LineTypes.AntiAlias);
                                Cv2.PutText(_destImage, "Cyan=GroundTruth, Green=Tracked", new OpenCvSharp.Point(14, 52), HersheyFonts.HersheySimplex, 0.46, new Scalar(220, 230, 240), 1, LineTypes.AntiAlias);

                                resultMessage += $": {tName} ({frames}f, {sw.Elapsed.TotalMilliseconds:F1}ms, {fps:F1}FPS) AvgErr={avgErr:F2}px, IoU={lastIou:F2}";
                            }
                        }
                        break;

                    case "Kalman Filter Trajectory Prediction":
                        {
                            if (parameters is KalmanFilterParams kfParams)
                            {
                                using Mat bgBase = _srcImage.Channels() == 3 ? _srcImage.Clone() :
                                    (_srcImage.Channels() == 4 ? _srcImage.CvtColor(ColorConversionCodes.BGRA2BGR) :
                                     _srcImage.CvtColor(ColorConversionCodes.GRAY2BGR));
                                int w = bgBase.Width, h = bgBase.Height;
                                _destImage = bgBase.Clone();

                                // 4차원 상태벡터 [x, y, vx, vy], 2차원 관측벡터 [x, y] 등속도 칼만 필터 구성
                                using var kf = new KalmanFilter(4, 2, 0);
                                kf.TransitionMatrix = Mat.FromArray(new float[,]
                                {
                                    { 1, 0, 1, 0 },
                                    { 0, 1, 0, 1 },
                                    { 0, 0, 1, 0 },
                                    { 0, 0, 0, 1 }
                                });
                                kf.MeasurementMatrix = Mat.FromArray(new float[,]
                                {
                                    { 1, 0, 0, 0 },
                                    { 0, 1, 0, 0 }
                                });
                                double qVal = kfParams.Mode == KalmanModeOption.StrongSmoothingLowQ ? 0.005 : kfParams.ProcessNoiseQ;
                                double rVal = kfParams.Mode == KalmanModeOption.StrongSmoothingLowQ ? 35.0 : kfParams.MeasurementNoiseR;
                                Cv2.SetIdentity(kf.ProcessNoiseCov, Scalar.All(qVal));
                                Cv2.SetIdentity(kf.MeasurementNoiseCov, Scalar.All(rVal));
                                Cv2.SetIdentity(kf.ErrorCovPost, Scalar.All(1.0));

                                int totalSteps = 44;
                                bool hasOcclusion = kfParams.Mode == KalmanModeOption.FullOcclusionPrediction;
                                int occStart = 17, occEnd = 27;

                                // 중앙 완전 가려짐(Occlusion) 터널 시각화
                                if (hasOcclusion)
                                {
                                    int ox1 = (int)(w * (0.08 + 0.84 * occStart / (totalSteps - 1.0)));
                                    int ox2 = (int)(w * (0.08 + 0.84 * occEnd / (totalSteps - 1.0)));
                                    using var occRoi = new Mat(_destImage, new OpenCvSharp.Rect(ox1, 70, ox2 - ox1, h - 140));
                                    using var darkMask = new Mat(occRoi.Size(), occRoi.Type(), new Scalar(45, 50, 62));
                                    Cv2.AddWeighted(occRoi, 0.35, darkMask, 0.65, 0, occRoi);
                                    Cv2.Rectangle(_destImage, new OpenCvSharp.Rect(ox1, 70, ox2 - ox1, h - 140), new Scalar(80, 140, 255), 2);
                                    Cv2.PutText(_destImage, "OCCLUSION ZONE (No Measurement)", new OpenCvSharp.Point(ox1 - 35, 92), HersheyFonts.HersheySimplex, 0.45, new Scalar(120, 200, 255), 1, LineTypes.AntiAlias);
                                }

                                var rng = new Random(68);
                                double NextGauss() => Math.Sqrt(-2.0 * Math.Log(1.0 - rng.NextDouble())) * Math.Cos(2.0 * Math.PI * rng.NextDouble());

                                var gtPts = new List<Point2f>();
                                var measPts = new List<Point2f?>();
                                var kalmanPts = new List<Point2f>();
                                double sumSqMeas = 0, sumSqKf = 0;
                                int measCount = 0;

                                for (int i = 0; i < totalSteps; i++)
                                {
                                    double t = i / (double)(totalSteps - 1);
                                    float gx = (float)(w * (0.08 + 0.84 * t));
                                    float gy = (float)(h * (0.58 - 0.14 * t - 0.05 * Math.Sin(t * Math.PI)));
                                    gtPts.Add(new Point2f(gx, gy));

                                    if (i == 0)
                                    {
                                        kf.StatePost.Set(0, 0, gx);
                                        kf.StatePost.Set(1, 0, gy);
                                        kf.StatePost.Set(2, 0, (float)(w * 0.84 / (totalSteps - 1)));
                                        kf.StatePost.Set(3, 0, (float)(-h * 0.14 / (totalSteps - 1)));
                                        kalmanPts.Add(new Point2f(gx, gy));
                                        measPts.Add(new Point2f(gx, gy));
                                        continue;
                                    }

                                    using Mat pred = kf.Predict();
                                    float px = pred.At<float>(0, 0);
                                    float py = pred.At<float>(1, 0);

                                    bool occluded = hasOcclusion && i >= occStart && i <= occEnd;
                                    if (!occluded)
                                    {
                                        float mx = gx + (float)(NextGauss() * kfParams.SensorNoiseSigma);
                                        float my = gy + (float)(NextGauss() * kfParams.SensorNoiseSigma);
                                        measPts.Add(new Point2f(mx, my));
                                        sumSqMeas += (mx - gx) * (mx - gx) + (my - gy) * (my - gy);
                                        measCount++;

                                        using Mat meas = Mat.FromArray(new float[,] { { mx }, { my } });
                                        using Mat corr = kf.Correct(meas);
                                        px = corr.At<float>(0, 0);
                                        py = corr.At<float>(1, 0);
                                    }
                                    else
                                    {
                                        measPts.Add(null);
                                        // 가려짐 구간에서는 관측 보정(Correct) 없이 Predict() 결과를 상태에 반영
                                        pred.CopyTo(kf.StatePost);
                                    }

                                    kalmanPts.Add(new Point2f(px, py));
                                    sumSqKf += (px - gx) * (px - gx) + (py - gy) * (py - gy);
                                }

                                // 궤적 그리기: Ground Truth(하늘색), 노이즈 관측점(빨간 X), 칼만 보정 궤적(초록선)
                                for (int i = 1; i < gtPts.Count; i++)
                                    Cv2.Line(_destImage, new OpenCvSharp.Point((int)gtPts[i - 1].X, (int)gtPts[i - 1].Y), new OpenCvSharp.Point((int)gtPts[i].X, (int)gtPts[i].Y), new Scalar(230, 200, 40), 2, LineTypes.AntiAlias);

                                foreach (var mp in measPts)
                                {
                                    if (!mp.HasValue) continue;
                                    int mx = (int)mp.Value.X, my = (int)mp.Value.Y;
                                    Cv2.DrawMarker(_destImage, new OpenCvSharp.Point(mx, my), new Scalar(50, 60, 240), MarkerTypes.TiltedCross, 10, 2, LineTypes.AntiAlias);
                                }

                                for (int i = 1; i < kalmanPts.Count; i++)
                                {
                                    bool inOcc = hasOcclusion && i >= occStart && i <= occEnd;
                                    Scalar col = inOcc ? new Scalar(0, 215, 255) : new Scalar(40, 230, 70);
                                    Cv2.Line(_destImage, new OpenCvSharp.Point((int)kalmanPts[i - 1].X, (int)kalmanPts[i - 1].Y), new OpenCvSharp.Point((int)kalmanPts[i].X, (int)kalmanPts[i].Y), col, 3, LineTypes.AntiAlias);
                                }

                                double rmseMeas = measCount > 0 ? Math.Sqrt(sumSqMeas / measCount) : 0;
                                double rmseKf = Math.Sqrt(sumSqKf / (totalSteps - 1));
                                double reduction = rmseMeas > 0 ? (1.0 - rmseKf / rmseMeas) * 100.0 : 0;
                                string redStr = reduction >= 0 ? $"-{reduction:F1}%" : $"+{-reduction:F1}%";

                                Cv2.PutText(_destImage, $"Kalman Filter (Q={qVal:F3}, R={rVal:F1}) | Meas RMSE={rmseMeas:F1}px -> KF RMSE={rmseKf:F1}px ({redStr})", new OpenCvSharp.Point(14, 28), HersheyFonts.HersheySimplex, 0.50, new Scalar(40, 235, 70), 2, LineTypes.AntiAlias);
                                Cv2.PutText(_destImage, "Cyan=True Path, Red X=Noisy Sensor, Green=KF Correct, Yellow=Occlusion Predict", new OpenCvSharp.Point(14, 52), HersheyFonts.HersheySimplex, 0.44, new Scalar(230, 235, 245), 1, LineTypes.AntiAlias);

                                resultMessage += $": Kalman ({kfParams.Mode}, Q={qVal:F3}, R={rVal:F1}) MeasRMSE={rmseMeas:F2}px -> KF_RMSE={rmseKf:F2}px ({redStr})";
                            }
                        }
                        break;

                }
            });

            // updateDisplayImage가 true일 때만 화면에 보여지는 이미지(_cachedProcessed)를 교체합니다.
            // Histogram인 경우에는 false이므로 이 블록이 실행되지 않아, 원래 이미지가 유지됩니다.
            if (updateDisplayImage)
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    _cachedProcessed = _destImage.ToBitmapSource();
                });
            }

            return resultMessage;
        }

        private void ApplyCustomEdgeFilter(Mat src, Mat dst, float[] dataX, float[] dataY, double scale, double delta, int kSize = 3)
        {
            using (Mat kX = new Mat(kSize, kSize, MatType.CV_32F))
            using (Mat kY = new Mat(kSize, kSize, MatType.CV_32F))
            using (Mat dx = new Mat())
            using (Mat dy = new Mat())
            using (Mat dx8u = new Mat())
            using (Mat dy8u = new Mat())
            {
                Marshal.Copy(dataX, 0, kX.Data, dataX.Length);
                Marshal.Copy(dataY, 0, kY.Data, dataY.Length);

                Cv2.Filter2D(src, dx, MatType.CV_16S, kX);
                Cv2.Filter2D(src, dy, MatType.CV_16S, kY);

                // 시각화를 위해 Scale 적용 및 절대값 변환
                Cv2.ConvertScaleAbs(dx, dx8u, scale, delta);
                Cv2.ConvertScaleAbs(dy, dy8u, scale, delta);

                // 두 결과를 합산 (0.5 대신 1.0을 사용하여 선명도 유지)
                Cv2.AddWeighted(dx8u, 1.0, dy8u, 1.0, 0, dst);
            }
        }


        private void CleanupImages()
        {
            if (_srcImage != null) { _srcImage.Dispose(); _srcImage = null; }
            if (_destImage != null) { _destImage.Dispose(); _destImage = null; }
        }
        public void Cleanup()
        {
            CleanupImages();
        }


        // 특정 이미지의 히스토그램을 계산하여 LastHistogramData에 저장
        private void CalculateHistogramForPopup(Mat image)
        {
            if (image == null || image.IsDisposed) return;

            // Normalize 결과는 보통 Gray이거나 Color일 수 있음.
            // 편의상 0번 채널(Blue or Gray)의 히스토그램만 계산하여 보여줌.
            Mat[] channels = Cv2.Split(image);
            Mat source = channels[0];
            LastHistogramChannel = 0; // Gray/Blue

            Mat hist = new Mat();
            int[] histSize = { 256 };
            Rangef[] ranges = { new Rangef(0, 256) };

            Cv2.CalcHist(new[] { source }, new[] { 0 }, null, hist, 1, histSize, ranges);

            float[] rawData = new float[256];
            hist.GetArray(out rawData);
            LastHistogramData = rawData;

            // 리소스 정리
            hist.Dispose();
            foreach (var c in channels) c.Dispose();
        }



        public ImageSource GetOriginalImage() => _cachedOriginal;
        public ImageSource GetProcessedImage() => _cachedProcessed;
    }
}
