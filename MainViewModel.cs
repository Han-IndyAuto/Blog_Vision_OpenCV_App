using Microsoft.Win32;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Vision_OpenCV_App
{
    public class MainViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }


        private OpenCVService _cvServices;

        // 상태바 정보 변수
        private string _originalImageInfo = "";     // 원본 이미지 정보 (파일 명, 크기)
        private string _lastProcessingResult = "";  // 마지막 알고리즘 처리 결과 정보

        #region Properties

        private string _mouseCoordinationInfo = "(X: 0, Y: 0)";
        public string MouseCoordinationInfo
        {
            get => _mouseCoordinationInfo; set
            {
                if(_mouseCoordinationInfo == value) return;
                _mouseCoordinationInfo = value;
                OnPropertyChanged();
            }
        }


        private ImageSource? _displayImage;
        public ImageSource? DisplayImage
        {
            // 화면이 "이미지 줘!" 하면 금고에서 꺼내줍니다.
            get => _displayImage;
            set
            {
                _displayImage = value;
                // "이미지가 바뀌었습니다!"라고 방송해서 화면이 다시 그려지게 합니다.
                OnPropertyChanged();
            }
        }

        private string _analysisResult = "Ready";
        public string AnalysisResult
        {
            get => _analysisResult;
            set { _analysisResult = value; OnPropertyChanged(); }
        }

        private bool _showOriginal;
        public bool ShowOriginal
        {
            get => _showOriginal;
            set
            {
                _showOriginal = value;
                // 체크박스 상태가 바뀜을 알림
                OnPropertyChanged();

                // 체크 상태가 바뀌면 이미지를 다시 불러옴 (원본 vs 결과)
                // [중요] 체크박스를 껐다 켰다 할 때마다 즉시 이미지를 바꿔 끼워줍니다.
                // (체크됨: 원본 보여줘 / 체크해제: 결과 보여줘)
                UpdateDisplay();

                // update : 상태바 정보도 갱신
                if(_showOriginal)
                {
                    AnalysisResult = _originalImageInfo;
                }
                else
                {
                    AnalysisResult = string.IsNullOrEmpty(_lastProcessingResult) ? "No Processing Result yet." : _lastProcessingResult;
                }
            }
        }

        // 작업 진행 상태를 나타내는 속성. (로딩 바 표시용)
        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (_isBusy == value) return;
                _isBusy = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<string> AlgorithmList { get; set; }

        private string? _selectedAlgorithm;
        public string? SelectedAlgorithm
        {
            get => _selectedAlgorithm;
            set
            {
                _selectedAlgorithm = value;
                OnPropertyChanged();

                // [핵심 로직] 
                // 사용자가 "이진화"를 선택하면 -> 이진화용 슬라이더 설정(Params)을 만듭니다.
                // 사용자가 "모폴로지"를 선택하면 -> 모폴로지용 설정(Params)을 만듭니다.
                // 알고리즘 선택 시 해당 파라미터 객체 생성
                CreateParametersForAlgorithm(value);

                // 알고리즘을 바꾸면 즉시 한번 실행.
                //ApplyAlgorithm(null); // 선택 즉시 적용
            }
        }

        private AlgorithmParameters? _currentParameters;
        public AlgorithmParameters? CurrentParameters
        {
            get => _currentParameters;
            set { _currentParameters = value; OnPropertyChanged(); }  // 원본
        }
        #endregion

        public MainViewModel()
        {
            _cvServices = new OpenCVService();

            AlgorithmList = new ObservableCollection<string>
            {
                //"ROI Selection (영역 설정)",
                //"Gray 처리", // (OpenCV 서비스 로직에서 예외처리 혹은 구현 필요, 여기선 생략)
                //"Morphology (모폴로지)",
                //"Edge Detection (엣지 검출)",
                //"Blob Analysis (블롭 분석)",
                //"TemplateMatching (TM)",
                //"Geometric Model Finder (GMF)" // 이름 유지, 내부 로직은 Template Matching

                "Threshold",
                "Otsu Threshold",
                "Adaptive Threshold",
                "Histogram",
                "Normalize",
                "Equalize",
                "CLAHE",
                "Geometric Transformation",
                "Affine Transform",
                "Perspective Transform",
                "Lens Distortion (Remap)",
                "Camera Calibration",
                "Manual Filter",
                "Auto Filter",
                "Edge Detection",
                "Morphology",
                "Image Pyramid",
                "Contour Detection",
                "Connected Components (Blob)",
                "Watershed Segmentation",
                "GrabCut & K-Means",
                "Hough Line Transform",
                "Probabilistic Hough Line",
                "Hough Circle Transform",
                "Distance Transform (Deep-Dive)",
                "Connected Components (Deep-Dive)",
                "Flood Fill Segmentation",
                "Watershed (Deep-Dive)",
                "GrabCut (Deep-Dive)",
                "Mean Shift Filtering",
                "Image Moments & Orientation",
                "Bounding Shapes & Fitting",
                "Polygon & Convexity Defects",
                "Hu Moments Shape Matching",
                "Template Matching (NMS)",
                "Corner Detection (Sub-pixel)",
                "Keypoints (SIFT / ORB / FAST)",
                "Feature Matching (Ratio Test)",
                "Homography GMF (RANSAC)",
                "DFT Frequency Filtering",
                "Image Inpainting (Telea / NS)",
                "Non-Local Means Denoising",
                "1D Edge Caliper Metrology",
                "QR & Barcode Detection",
                "Average Hash Matching",
                "SimpleBlob & Feature2D (GFTT/AKAZE)",
                "Panorama Stitching",
                "Video Background Subtraction (MOG2/KNN)",
                "Optical Flow (LK / Farneback)",
                "MeanShift & CamShift Tracking",
                "OpenCV Tracking API (CSRT/KCF/MIL)",
                "Kalman Filter Trajectory Prediction",

            };
        }

        private void UpdateDisplay()
        {
            if (ShowOriginal)
                // 체크박스가 켜져있으면 -> MilService에게 "원본 내놔"라고 함
                DisplayImage = _cvServices.GetOriginalImage();
            else
                // 꺼져있으면 -> "결과물 내놔"라고 함
                DisplayImage = _cvServices.GetProcessedImage();
        }

        private void CreateParametersForAlgorithm(string? algoName)
        {
            // 선택된 이름에 따라 적절한 설정 클래스 생성
            switch (algoName)
            {
                case "Threshold":
                    // 이진화 설정을 담을 그릇을 새로 만듭니다. (기본값 128 등 포함)
                    CurrentParameters = new ThresholdParams();
                    break;

                case "Adaptive Threshold":
                    CurrentParameters = new AdaptiveThresholdParams();
                    break;

                case "Otsu Threshold":
                    // Otsu는 별도 설정이 필요 없으므로 null
                    CurrentParameters = new OtsuParams();
                    break;

                case "Histogram":
                    CurrentParameters = new HistogramParams();
                    break;

                case "Normalize":
                    CurrentParameters = new NormalizeParams();
                    break;

                case "Equalize":
                    CurrentParameters = new EqualizeParams();
                    break;

                case "CLAHE":
                    CurrentParameters = new ClaheParams();
                    break;

                case "Geometric Transformation":
                    CurrentParameters = new GeometricParams();
                    break;

                case "Affine Transform":
                    CurrentParameters = new AffineParams();
                    break;

                case "Perspective Transform":
                    CurrentParameters = new PerspectiveParams();
                    break;

                case "Lens Distortion (Remap)":
                    CurrentParameters = new RemapParams();
                    break;

                case "Camera Calibration":
                    CurrentParameters = new CameraCalibrationParams();
                    break;

                case "Manual Filter":
                    CurrentParameters = new ManualFilterParams();
                    break;

                case "Auto Filter":
                    CurrentParameters = new AutoFilterParams();
                    break;

                case "Edge Detection":
                    CurrentParameters = new EdgeDetectionParams();
                    break;

                case "Morphology":
                    CurrentParameters = new MorphologyParams();
                    break;

                case "Image Pyramid":
                    CurrentParameters = new ImagePyramidParams();
                    break;

                case "Contour Detection":
                    CurrentParameters = new ContourDetectionParams();
                    break;

                case "Connected Components (Blob)":
                    CurrentParameters = new ConnectedComponentsParams();
                    break;

                case "Watershed Segmentation":
                    CurrentParameters = new WatershedParams();
                    break;

                case "GrabCut & K-Means":
                    CurrentParameters = new GrabCutKMeansParams();
                    break;

                case "Hough Line Transform":
                    CurrentParameters = new HoughLineParams();
                    break;

                case "Probabilistic Hough Line":
                    CurrentParameters = new HoughLinesPParams();
                    break;

                case "Hough Circle Transform":
                    CurrentParameters = new HoughCircleParams();
                    break;

                case "Distance Transform (Deep-Dive)":
                    CurrentParameters = new DistanceTransformParams();
                    break;

                case "Connected Components (Deep-Dive)":
                    CurrentParameters = new ConnectedComponentsDeepParams();
                    break;

                case "Flood Fill Segmentation":
                    CurrentParameters = new FloodFillParams();
                    break;

                case "Watershed (Deep-Dive)":
                    CurrentParameters = new WatershedDeepParams();
                    break;

                case "GrabCut (Deep-Dive)":
                    CurrentParameters = new GrabCutDeepParams();
                    break;

                case "Mean Shift Filtering":
                    CurrentParameters = new MeanShiftParams();
                    break;

                case "Image Moments & Orientation":
                    CurrentParameters = new ImageMomentsParams();
                    break;

                case "Bounding Shapes & Fitting":
                    CurrentParameters = new BoundingShapesParams();
                    break;

                case "Polygon & Convexity Defects":
                    CurrentParameters = new PolygonConvexityParams();
                    break;

                case "Hu Moments Shape Matching":
                    CurrentParameters = new HuMomentsMatchParams();
                    break;

                case "Template Matching (NMS)":
                    CurrentParameters = new TemplateMatchingParams();
                    break;

                case "Corner Detection (Sub-pixel)":
                    CurrentParameters = new CornerDetectionParams();
                    break;

                case "Keypoints (SIFT / ORB / FAST)":
                    CurrentParameters = new KeypointDetectorParams();
                    break;

                case "Feature Matching (Ratio Test)":
                    CurrentParameters = new FeatureMatchingParams();
                    break;

                case "Homography GMF (RANSAC)":
                    CurrentParameters = new HomographyGmfParams();
                    break;

                case "DFT Frequency Filtering":
                    CurrentParameters = new DftFilterParams();
                    break;

                case "Image Inpainting (Telea / NS)":
                    CurrentParameters = new InpaintingParams();
                    break;

                case "Non-Local Means Denoising":
                    CurrentParameters = new NonLocalMeansParams();
                    break;

                case "1D Edge Caliper Metrology":
                    CurrentParameters = new EdgeCaliperParams();
                    break;

                case "QR & Barcode Detection":
                    CurrentParameters = new QrBarcodeParams();
                    break;

                case "Average Hash Matching":
                    CurrentParameters = new AverageHashParams();
                    break;

                case "SimpleBlob & Feature2D (GFTT/AKAZE)":
                    CurrentParameters = new SimpleBlobFeatureParams();
                    break;

                case "Panorama Stitching":
                    CurrentParameters = new PanoramaStitchingParams();
                    break;

                case "Video Background Subtraction (MOG2/KNN)":
                    CurrentParameters = new BgSubtractionParams();
                    break;

                case "Optical Flow (LK / Farneback)":
                    CurrentParameters = new OpticalFlowParams();
                    break;

                case "MeanShift & CamShift Tracking":
                    CurrentParameters = new MeanCamShiftParams();
                    break;

                case "OpenCV Tracking API (CSRT/KCF/MIL)":
                    CurrentParameters = new ObjectTrackerApiParams();
                    break;

                case "Kalman Filter Trajectory Prediction":
                    CurrentParameters = new KalmanFilterParams();
                    break;

                default:
                    CurrentParameters = null; // 설정이 필요 없는 경우
                    break;
            }
        }


        private async void LoadImage(object obj)
        {
            OpenFileDialog dlg = new OpenFileDialog { Filter = "Image Files|*.bmp;*.jpg;*.png" };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true; // 로딩 시작 알림 (UI 프리징 방지)
                    AnalysisResult = "Loading Image...";

                    // 비동기 함수 호출 (await로 기다림, UI 스레드는 자유로움)
                    await _cvServices.LoadImageAsync(dlg.FileName);

                    // 파일 이름 및 이미지 크기 정보 추출
                    string fileName = Path.GetFileName(dlg.FileName);
                    int width = _cvServices._srcImage.Width;
                    int height = _cvServices._srcImage.Height;

                    // 상태바 정보 업데이트
                    _originalImageInfo = $"Image Loaded Successfully. [{fileName} (W:{width}, H:{height})]";
                    _lastProcessingResult = ""; // 이미지 로드 시 이전 결과는 초기화

                    ShowOriginal = true;
                    UpdateDisplay();
                    //AnalysisResult = $"Image Loaded Successfully. [{fileName} (W:{width}, H:{height})]";
                    AnalysisResult = _originalImageInfo;
                }
                catch (Exception ex)
                {
                    AnalysisResult = "Load Error: " + ex.Message;
                }
                finally
                {
                    IsBusy = false; // 로딩 종료
                }
            }
        }

        public async Task LoadImageDirectAsync(string filePath)
        {
            IsBusy = true;
            AnalysisResult = "Loading Image...";
            await _cvServices.LoadImageAsync(filePath);
            string fileName = Path.GetFileName(filePath);
            int width = _cvServices._srcImage.Width;
            int height = _cvServices._srcImage.Height;
            _originalImageInfo = $"Image Loaded Successfully. [{fileName} (W:{width}, H:{height})]";
            _lastProcessingResult = "";
            ShowOriginal = true;
            UpdateDisplay();
            AnalysisResult = _originalImageInfo;
            IsBusy = false;
        }

        public async Task ApplyAlgorithmDirectAsync()
        {
            if (string.IsNullOrEmpty(SelectedAlgorithm)) return;
            IsBusy = true;
            AnalysisResult = "Processing...";
            string result = await _cvServices.ProcessImageAsync(SelectedAlgorithm, CurrentParameters);
            _lastProcessingResult = result;
            AnalysisResult = result;
            ShowOriginal = false;
            UpdateDisplay();
            IsBusy = false;
        }

        private async void ApplyAlgorithm(object obj)
        {
            if (string.IsNullOrEmpty(SelectedAlgorithm)) return;
            if (IsBusy) return; // 작업 중 중복 실행 방지

            try
            {
                IsBusy = true;
                AnalysisResult = "Processing...";

                // 비동기 처리 호출
                string result = await _cvServices.ProcessImageAsync(SelectedAlgorithm, CurrentParameters);

                // 상태바 정보 업데이트
                _lastProcessingResult = result;

                if (result == "This Image is Gray Image.")
                {
                    MessageBox.Show("Gray 영상입니다.", "Gray Image", MessageBoxButton.OK);
                }

                AnalysisResult = result;
                ShowOriginal = false;
                UpdateDisplay();

                // 히스토그램 알고리즘의 경우, 팝업 윈도우 표시
                //if(SelectedAlgorithm == "Histogram" && _cvServices.LastHistogramData != null)
                if((SelectedAlgorithm == "Histogram" || SelectedAlgorithm == "Normalize" || SelectedAlgorithm == "Equalize" || SelectedAlgorithm == "CLAHE") 
                    && _cvServices.LastHistogramData != null)
                {
                    HistogramWindow histWin = new HistogramWindow(_cvServices.LastHistogramData, _cvServices.LastHistogramChannel);
                    histWin.Owner = Application.Current.MainWindow; // 부모 창 설정
                    histWin.Show();
                }
            }
            catch (Exception ex)
            {
                AnalysisResult = "처리 중 에러: " + ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }


        public void CropImage(int x, int y, int w, int h)
        {
            try
            {
                _cvServices.CropImage(x, y, w, h);
                ShowOriginal = true; // 잘린 이미지가 원본이므로 원본 보기로 전환.
                UpdateDisplay();

                //AnalysisResult = $"이미지 자르기 완료 (크기:{w} x {h})";

                _originalImageInfo = $"이미지 자르기 완료 (크기:{w} x {h})";
                AnalysisResult = _originalImageInfo;
            }
            catch (Exception ex)
            {
                // 예외 처리: 로그 기록 또는 사용자 알림
                Console.WriteLine($"AnalysisResult = Error: {ex.Message}");
            }
        }

        public void SaveRoiImage(string path, int x, int y, int w, int h)
        {
            try
            {
                _cvServices.SaveRoiImage(path, x, y, w, h);
                AnalysisResult = $"ROI 저장 완료: {path}";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"AnalysisResult = Error: {ex.Message}");
            }
        }

        // [신규] 처리된 결과 이미지 저장 기능
        private void SaveProcessedImage(object obj)
        {
            // 처리된 이미지가 없으면 리턴 (ShowOriginal이 false일 때만 저장 가능하게 하거나, 내부에서 체크)
            if (_cvServices.GetProcessedImage() == null)
            {
                MessageBox.Show("저장할 처리된 이미지가 없습니다.");
                return;
            }

            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "PNG Image|*.png|JPEG Image|*.jpg;*.jpeg|Bitmap Image|*.bmp|All Files|*.*";
            dlg.FileName = "Processed_Image";

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    _cvServices.SaveProcessedImage(dlg.FileName);
                    AnalysisResult = $"이미지 저장 완료: {dlg.FileName}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"저장 실패: {ex.Message}");
                }
            }
        }

        // 프로그램 종료 시 호출되어 메모리를 청소합니다.
        public void Cleanup() => _cvServices.Cleanup();

        
        // [Run Calibration] 버튼 클릭 시 실행
        // [핵심] 캘리브레이션 실행 함수 (속성창의 버튼과 연결됨)
        private async void ExecuteCalibrationRun(object obj)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Multiselect = true;
            dlg.Title = "Select Chessboard Images for Calibration";
            dlg.Filter = "Image Files|*.bmp;*.jpg;*.png";

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true;
                    AnalysisResult = "Calibrating Camera...";

                    // [수정] UI (CurrentParameters)에서 사용자가 입력한 W, H 값을 가져옵니다.
                    int w = 9; // 기본값
                    int h = 6; // 기본값

                    if (CurrentParameters is CameraCalibrationParams param)
                    {
                        w = param.PatternWidth;
                        h = param.PatternHeight;
                    }

                    // 서비스 함수 호출 (패턴 크기 전달)
                    double rms = await Task.Run(() => _cvServices.RunCalibration(dlg.FileNames.ToList(), w, h));

                    if (rms >= 0)
                    {
                        // 결과값을 UI에 업데이트 (RMS 텍스트)
                        if (CurrentParameters is CameraCalibrationParams p)
                        {
                            p.RmsText = $"RMS Error: {rms:F4}";
                        }

                        AnalysisResult = $"Calibration Completed. RMS: {rms:F4}";
                        MessageBox.Show($"캘리브레이션 완료!\nRMS 오차: {rms:F4}\nCalibrationData.json 저장됨.");
                    }
                    else
                    {
                        AnalysisResult = "Calibration Failed.";
                        MessageBox.Show($"캘리브레이션 실패: 체스보드 패턴을 찾을 수 없습니다.\n설정된 코너 개수(W:{w}, H:{h})가 맞는지 확인하세요.");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error: " + ex.Message);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        // --- Commands ---
        // 버튼과 연결되는 끈(Command)입니다.
        public ICommand LoadImageCommand => new RelayCommand(LoadImage);
        public ICommand ApplyAlgorithmCommand => new RelayCommand(ApplyAlgorithm);

        // [신규] 저장 커맨드
        public ICommand SaveProcessedImageCommand => new RelayCommand(SaveProcessedImage);

        // 캘리브레이션 실행 명령
        public ICommand CalibrateCameraCommand => new RelayCommand(ExecuteCalibrationRun);

    }

    public class RelayCommand : ICommand
    {
        // [1] 실제 실행할 함수를 담아두는 변수
        // 나중에 버튼을 누르면 어떤 함수를 실행해야 하는지 기억해두는 곳입니다.
        // Action<object>: "매개변수 하나를 받고, 리턴값이 없는 함수"라는 뜻
        private readonly Action<object> _execute;

        // [2] 생성자 (심부름 시키기)
        // 생성자입니다. RelayCommand를 처음 만들 때 호출
        // 외부(MainViewModel)에서 "야, 버튼 누르면 LoadImage 함수 실행해!"라고 전달해주면, 그걸 받아서 위의 _execute 변수에 저장
        // 코드 예시: new RelayCommand(LoadImage) -> _execute에 LoadImage가 저장됨.
        public RelayCommand(Action<object> execute) => _execute = execute;

        // [3] 실행 가능 여부 확인 (버튼 활성화/비활성화 결정)
        // 의미: "지금 이 명령을 실행할 수 있나요?"라고 버튼이 물어보는 함수
        // 이 함수가 true를 반환하면 -> 버튼이 활성화(Enable) 됩니다.
        // 이 함수가 false를 반환하면 -> 버튼이 자동으로 비활성화(Disable, 회색) 됩니다.
        // 현재코드에서는 true로 되어 있으므로, **"언제든지 실행 가능해!"**라고 답하는 것입니다. (버튼이 항상 눌리는 상태)
        public bool CanExecute(object parameter) => true;

        // [4] 실제 실행 (버튼 눌렀을 때 동작)
        // 의미: "실제 실행(Execute)!" 입니다.
        // 역할: 사용자가 버튼을 클릭하면, WPF가 자동으로 이 함수를 호출합니다.
        // 그러면 이 함수는 아까 [1]번에 저장해뒀던 진짜 함수(_execute)를 대리 호출(Relay) 해줍니다.
        // 결과적으로 LoadImage()가 실행
        public void Execute(object parameter) => _execute(parameter);

        // [5] 상태 변경 알림 이벤트 (필수 규칙)
        // 의미: ICommand 인터페이스(규칙)를 지키기 위해 반드시 있어야 하는 이벤트
        // 역할: "실행 가능 여부(CanExecute의 결과)가 바뀌었으니 버튼 상태를 다시 확인해봐!"라고 UI에게 알려주는 신호입니다.
        // 현재 코드: 이 심플 버전에서는 CanExecute가 항상 true이므로, 이 이벤트를 따로 사용하지 않고 선언만 해둔 것입니다.
        public event EventHandler CanExecuteChanged;
    }
}
