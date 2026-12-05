using OpenCvSharp;      // 추가.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Vision_OpenCV_App
{
    public abstract class AlgorithmParameters : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class ThresholdParams : AlgorithmParameters
    {
        private byte _thresholdValue = 128;
        public byte ThresholdValue
        {
            get => _thresholdValue;
            set
            {
                if (_thresholdValue == value) return;
                _thresholdValue = value;

                //OnPropertyChanged("ThresholdValue");
                OnPropertyChanged();
            }
        }

        private byte _thresholdMax = 255;
        public byte ThresholdMax
        {
            get => _thresholdMax;
            set
            {
                if (_thresholdMax == value) return;
                _thresholdMax = value;

                OnPropertyChanged();
            }
        }
    }


    public class OtsuParams : AlgorithmParameters
    {
        private ThresholdTypes _selectedType = ThresholdTypes.Binary;

        public ThresholdTypes SelectedType
        {
            get => _selectedType;
            set
            {
                if (_selectedType == value) return;

                _selectedType = value;
                OnPropertyChanged();
            }
        }

        // 콤보박스에 표시할 목록 (Otsu, Triangle 등 자동 계산 플래그는 제외)
        public List<ThresholdTypes> ThresholdTypesSource { get; } = new List<ThresholdTypes>
        {
            ThresholdTypes.Binary,
            ThresholdTypes.BinaryInv,
            ThresholdTypes.Trunc,
            //ThresholdTypes.ToZero,
            //ThresholdTypes.ToZeroInv
        };
    }

    public class AdaptiveThresholdParams : AlgorithmParameters
    {
        private int _blockSize = 11;
        public int BlockSize
        {
            get => _blockSize;
            set
            {
                if (_blockSize == value) return;

                if (value % 2 == 0) value++;    // 짝수가 들어오면 +1 해서 홀수 생성.
                if (value < 3) value = 3;        // 최소값 3

                _blockSize = value;
                OnPropertyChanged();
            }
        }
        private double _constantC = 2.0;
        public double ConstantC
        {
            get => _constantC;
            set
            {
                if (_constantC == value) return;
                _constantC = value;
                OnPropertyChanged();
            }
        }

        // 적응형 방식 선택(MeanC vs GaussianC)
        private AdaptiveThresholdTypes _adaptiveMethod = AdaptiveThresholdTypes.MeanC;
        public AdaptiveThresholdTypes AdaptiveMethod
        {
            get => _adaptiveMethod;
            set
            {
                if (_adaptiveMethod == value) return;
                _adaptiveMethod = value;
                OnPropertyChanged();
            }
        }

        // [추가] 결과 타입 선택 (Binary vs BinaryInv)
        private ThresholdTypes _thresholdType = ThresholdTypes.Binary;
        public ThresholdTypes ThresholdType
        {
            get => _thresholdType;
            set
            {
                if (_thresholdType == value) return;
                _thresholdType = value;
                OnPropertyChanged();
            }
        }

        public List<AdaptiveThresholdTypes> AdaptiveMethodSource { get; } = new List<AdaptiveThresholdTypes>
        {
            AdaptiveThresholdTypes.MeanC,
            AdaptiveThresholdTypes.GaussianC
        };

        public List<ThresholdTypes> ThresholdTypesSource { get; } = new List<ThresholdTypes>
        {
            ThresholdTypes.Binary,
            ThresholdTypes.BinaryInv
        };
    }


    public enum HistogramMaskMode
    {
        None,
        CenterCircle,   // 중앙 원형 마스크
        LeftHalf,       // 왼쪽 절반
        RightHalf       // 오른쪽 절반
    }

    public enum ColorChannel
    {
        Blue_Gray = 0,
        Green = 1,
        Red = 2
    }

    public class HistogramParams : AlgorithmParameters
    {
        private ColorChannel _channel = ColorChannel.Blue_Gray;
        public ColorChannel Channel
        {
            get => _channel;
            set { if (_channel != value) { _channel = value; OnPropertyChanged(); } }
        }

        private int _histSize = 256;
        public int HistSize
        {
            get => _histSize;
            set
            {
                if (value < 1) value = 1;
                if (value > 256) value = 256;
                if (_histSize != value) { _histSize = value; OnPropertyChanged(); }
            }
        }

        private float _rangeMin = 0;
        public float RangeMin
        {
            get => _rangeMin;
            set { if (_rangeMin != value) { _rangeMin = value; OnPropertyChanged(); } }
        }

        private float _rangeMax = 256;
        public float RangeMax
        {
            get => _rangeMax;
            set { if (_rangeMax != value) { _rangeMax = value; OnPropertyChanged(); } }
        }

        private HistogramMaskMode _maskMode = HistogramMaskMode.None;
        public HistogramMaskMode MaskMode
        {
            get => _maskMode;
            set { if (_maskMode != value) { _maskMode = value; OnPropertyChanged(); } }
        }

        public List<ColorChannel> ChannelSource { get; } = Enum.GetValues(typeof(ColorChannel)).Cast<ColorChannel>().ToList();
        public List<HistogramMaskMode> MaskModeSource { get; } = Enum.GetValues(typeof(HistogramMaskMode)).Cast<HistogramMaskMode>().ToList();
    }


    public class NormalizeParams : AlgorithmParameters
    {
        private double _alpha = 0.0;
        public double Alpha
        {
            get => _alpha;
            set
            {
                if (_alpha == value) return;

                _alpha = value;
                OnPropertyChanged();
            }
        }

        private double _beta = 255;
        public double Beta
        {
            get => _beta;
            set
            {
                if (_beta == value) return;
                _beta = value;
                OnPropertyChanged();
            }
        }

        private NormTypes _normType = NormTypes.MinMax;
        public NormTypes NormType
        {
            get => _normType;
            set
            {
                if (_normType == value) return;
                _normType = value;
                OnPropertyChanged();
            }
        }

        public List<NormTypes> NormTypeSource { get; } = new List<NormTypes>
        {
            NormTypes.MinMax,
            NormTypes.L1,
            NormTypes.L2,
            NormTypes.INF
        };
    }



    public class EqualizeParams : AlgorithmParameters
    {
        // EqualizeHist는 별도 파라미터가 없습니다.
    }

    // [신규] CLAHE 파라미터 추가
    public class ClaheParams : AlgorithmParameters
    {
        // 대비 제한 값 (기본 40.0)
        private double _clipLimit = 40.0;
        public double ClipLimit
        {
            get => _clipLimit;
            set { if (_clipLimit != value) { _clipLimit = value; OnPropertyChanged(); } }
        }

        // 타일 그리드 크기 (기본 8 -> 8x8)
        private int _tileGridSize = 8;
        public int TileGridSize
        {
            get => _tileGridSize;
            set
            {
                if (value < 1) value = 1;
                if (_tileGridSize != value) { _tileGridSize = value; OnPropertyChanged(); }
            }
        }
    }


    // [신규] Geometric Transformation 파라미터 (통합)
    public class GeometricParams : AlgorithmParameters
    {
        // 이동 (X축)
        private double _moveX = 0;
        public double MoveX
        {
            get => _moveX;
            set
            {
                if (_moveX == value) return;

                _moveX = value;
                OnPropertyChanged();
            }
        }

        // 이동 (Y축)
        private double _moveY = 0;
        public double MoveY
        {
            get => _moveY;
            set
            {
                if (_moveY == value) return;

                _moveY = value;
                OnPropertyChanged();
            }
        }

        // 회전 각도 (Degrees)
        private double _angle = 0;
        public double Angle
        {
            get => _angle;
            set
            {
                if (_angle == value) return;

                _angle = value;
                OnPropertyChanged();
            }
        }

        // 확대/축소 비율 (Scale Factor, 1.0 = 원본)
        private double _scale = 1.0;
        public double Scale
        {
            get => _scale;
            set
            {
                if (_scale == value) return;

                _scale = value;
                OnPropertyChanged();
            }
        }

        // 보간법 (Interpolation Method)
        private InterpolationFlags _interpolation = InterpolationFlags.Linear;
        public InterpolationFlags Interpolation
        {
            get => _interpolation;
            set
            {
                if (_interpolation != value) return;

                _interpolation = value;
                OnPropertyChanged();
            }
        }

        // 보간법 선택 목록
        public List<InterpolationFlags> InterpolationSource { get; } = new List<InterpolationFlags>
        {
            InterpolationFlags.Nearest, // 빠름, 계단현상
            InterpolationFlags.Linear,  // 기본, 부드러움
            InterpolationFlags.Cubic,   // 더 부드러움 (느림)
            InterpolationFlags.Lanczos4 // 고품질 (가장 느림)
        };
    }

    public class AffineParams : AlgorithmParameters
    {
        // 화면에 보여줄 텍스트 정보
        public string PointInfo => $"P1:({Pt1.X:F0}, {Pt1.Y:F0}) P2:({Pt2.X:F0}, {Pt2.Y:F0}) P3:({Pt3.X:F0}, {Pt3.Y:F0})";

        // 3개의 점 좌표 (화면 표시 및 warpAffine 입력)
        private Point2f _pt1 = new Point2f();
        public Point2f Pt1
        {
            get => _pt1;
            set
            {
                if (_pt1 == value) return;

                _pt1 = value;
                OnPropertyChanged(nameof(PointInfo));
            }
        }
        private Point2f _pt2 = new Point2f();
        public Point2f Pt2
        {
            get => _pt2;
            set
            {
                if (_pt2 == value) return;

                _pt2 = value;
                OnPropertyChanged(nameof(PointInfo));
            }
        }
        private Point2f _pt3 = new Point2f();
        public Point2f Pt3
        {
            get => _pt3;
            set
            {
                if (_pt3 == value) return;

                _pt3 = value;
                OnPropertyChanged(nameof(PointInfo));
            }
        }


        // Interpolation Method
        private InterpolationFlags _interpolation = InterpolationFlags.Linear;
        public InterpolationFlags Interpolation
        {
            get => _interpolation;
            set
            {
                if (_interpolation == value) return;

                _interpolation = value;
                OnPropertyChanged();
            }
        }

        public List<InterpolationFlags> InterpolationSource { get; } = new List<InterpolationFlags>
        {
            InterpolationFlags.Nearest,
            InterpolationFlags.Linear,
            InterpolationFlags.Cubic,
            InterpolationFlags.Lanczos4
        };
    }


    // [신규] Perspective Transform 파라미터 (4개의 점)
    public class PerspectiveParams : AlgorithmParameters
    {
        public string PointInfo => $"P1:({Pt1.X:F0},{Pt1.Y:F0})  P2:({Pt2.X:F0},{Pt2.Y:F0})\nP3:({Pt3.X:F0},{Pt3.Y:F0})  P4:({Pt4.X:F0},{Pt4.Y:F0})";

        private Point2f _pt1 = new Point2f(0, 0);
        public Point2f Pt1 
        { 
            get => _pt1; 
            set 
            {
                if (_pt1 == value) return; 

                _pt1 = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(PointInfo));
            } 
        }

        private Point2f _pt2 = new Point2f(0, 0);
        public Point2f Pt2 
        { 
            get => _pt2; 
            set 
            {
                if (_pt2 == value) return; 

                _pt2 = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(PointInfo));
            } 
        }

        private Point2f _pt3 = new Point2f(0, 0);
        public Point2f Pt3 
        { 
            get => _pt3; 
            set 
            {
                if (_pt3 == value) return; 

                _pt3 = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(PointInfo)); 
            } 
        }

        private Point2f _pt4 = new Point2f(0, 0);
        public Point2f Pt4 
        { 
            get => _pt4; 
            set 
            {
                if (_pt4 == value) return; 

                _pt4 = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(PointInfo));
            } 
        }

        

        private InterpolationFlags _interpolation = InterpolationFlags.Linear;
        public InterpolationFlags Interpolation
        {
            get => _interpolation;
            set { if (_interpolation != value) { _interpolation = value; OnPropertyChanged(); } }
        }

        public List<InterpolationFlags> InterpolationSource { get; } = new List<InterpolationFlags>
        {
            InterpolationFlags.Nearest,
            InterpolationFlags.Linear,
            InterpolationFlags.Cubic,
            InterpolationFlags.Lanczos4
        };
    }

    // 왜곡 모드 선택 열거형
    public enum DistortionMode
    {
        SinCosWave,     // 기존 물결 효과
        LensSimulate    // 신규 볼록/오목 렌즈 효과
    }

    // [신규] Remap (Lens Distortion) 파라미터
    public class RemapParams : AlgorithmParameters
    {
        private DistortionMode _mode = DistortionMode.SinCosWave;
        public DistortionMode Mode
        {
            get => _mode;
            set
            {
                if (_mode == value) return;

                _mode = value;
                OnPropertyChanged();
            }
        }

        // 파장 (Wavelength)
        private double _wavelength = 20.0;
        public double Wavelength
        {
            get => _wavelength;
            set 
            {
                if (_wavelength == value) return; 
                    
                _wavelength = value; 
                OnPropertyChanged();
            }
        }

        // 진폭 (Amplitude)
        private double _amplitude = 10.0;
        public double Amplitude
        {
            get => _amplitude;
            set
            {
                if (_amplitude == value) return; 
                
                _amplitude = value; 
                OnPropertyChanged();
            }
        }

        // 위상 (Phase)
        private double _phase = 0.0;
        public double Phase
        {
            get => _phase;
            set
            {
                if (_phase == value) return; 
               
                _phase = value; 
                OnPropertyChanged();
            }
        }

        public string PointInfo => $"Center: ({Center.X:F0}, {Center.Y:F0})";

        private Point2f _center = new Point2f(0, 0);
        public Point2f Center
        {
            get => _center;
            set
            {
                if (_center == value) return;
                _center = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PointInfo));
            }
        }

        private double _exponent = 1.0; // 1.0=원본, <1.0 오목, >1.0 볼록
        public double Exponent
        {
            get => _exponent;
            set 
            { 
                if (_exponent == value) return; 
                
                _exponent = value; 
                OnPropertyChanged();
            }
        }

        private double _scale = 0.5; // 반경 크기 비율
        public double Scale
        {
            get => _scale;
            set 
            {
                if (_scale == value) return; 
                
                _scale = value; 
                OnPropertyChanged();
            }
        }



        // 보간법
        private InterpolationFlags _interpolation = InterpolationFlags.Linear;
        public InterpolationFlags Interpolation
        {
            get => _interpolation;
            set 
            {
                if (_interpolation == value) return; 
                
                _interpolation = value; 
                OnPropertyChanged();  
            }
        }

        public List<InterpolationFlags> InterpolationSource { get; } = new List<InterpolationFlags>
        {
            InterpolationFlags.Nearest,
            InterpolationFlags.Linear,
            InterpolationFlags.Cubic,
            InterpolationFlags.Lanczos4
        };

        // 소스 목록
        public List<DistortionMode> ModeSource { get; } = Enum.GetValues(typeof(DistortionMode)).Cast<DistortionMode>().ToList();
    }


    public class CameraCalibrationParams : AlgorithmParameters
    {
        // 캘리브레이션 실행 버튼과 연결될 커맨드
        //public ICommand CalibrateCommand { get; set; }

        // 계산된 RMS 오차를 화면에 보여줄 문자열
        private string _rmsText = "RMS Error: N/A";
        public string RmsText
        {
            get => _rmsText;
            set
            {
                if (_rmsText == value) return;

                _rmsText = value;
                OnPropertyChanged();
            }
        }

        // 체스보드 가로 내부 코너 개수
        private int _patternWidth = 9;
        public int PatternWidth
        {
            get => _patternWidth;
            set 
            {
                if (_patternWidth == value) return; 

                _patternWidth = value; 
                OnPropertyChanged();
            }
        }

        // 체스보드 세로 내부 코너 개수
        private int _patternHeight = 6;
        public int PatternHeight
        {
            get => _patternHeight;
            set 
            {
                if (_patternHeight == value) return; 

                _patternHeight = value; 
                OnPropertyChanged();
            }
        }
    }


    // Manual Filter parameter (Filter2D)
    public enum FilterKernelType
    {
        Blur,
        Edge,
        Sharpen,
    }

    public class ManualFilterParams : AlgorithmParameters
    {
        private FilterKernelType _selectedKernelType = FilterKernelType.Blur;
        public FilterKernelType SelectedKernelType
        {
            get => _selectedKernelType;
            set
            {
                if (_selectedKernelType == value) return;

                _selectedKernelType = value;
                UpdateKernelValue();
                OnPropertyChanged();
            }
        }

        private string _kernelInfo = "";
        public string KernelInfo
        {
            get => _kernelInfo;
            private set
            {
                if (_kernelInfo == value) return;

                _kernelInfo = value;
                OnPropertyChanged();
            }
        }

        // 실제 연산에 사용할 커널 데이터 배열
        public float[] KernelData { get; private set; }

        private string _ddepthInfo = "CV_8U";
        public string DDepthInfo
        {
            get => _ddepthInfo;
            private set
            {
                if (_ddepthInfo == value) return;

                _ddepthInfo = value;
                OnPropertyChanged();
            }
        }

        private int _anchorX = -1;
        public int AnchorX
        {
            get => _anchorX;
            set
            {
                if (_anchorX == value) return;

                _anchorX = value;
                OnPropertyChanged();
            }
        }

        private int _anchorY = -1;
        public int AnchorY
        {
            get => _anchorY;
            set
            {
                if (_anchorY == value) return;

                _anchorY = value;
                OnPropertyChanged();
            }
        }

        private double _delta = 0.0;
        public double Delta
        {
            get => _delta;
            set
            {
                if (_delta == value) return;

                _delta = value;
                OnPropertyChanged();
            }
        }

        private BorderTypes _borderType = BorderTypes.Default;
        public BorderTypes BorderType
        {
            get => _borderType;
            set
            {
                if (_borderType == value) return;

                _borderType = value;
                OnPropertyChanged();
            }
        }

        public List<FilterKernelType> KernelTypeSource { get; } = Enum.GetValues(typeof(FilterKernelType))  // FilterKernelType 안에 정의된 모든 값(Blur, Edge, Sharpen)을 가져옴 (Array 형태)
            .Cast<FilterKernelType>()       // 가져온 값들을 명확하게 FilterKernelType이라는 구체적인 자료형으로 변환
            .ToList();                      // 최종적으로 WPF가 가장 잘 다루는 컬렉션 형태인 List로 변환하여 저장
        public List<BorderTypes> BorderTypeSource { get; } = Enum.GetValues(typeof(BorderTypes)).Cast<BorderTypes>().ToList();

        public ManualFilterParams()
        {
            UpdateKernelValue();
        }



        private void UpdateKernelValue()
        {
            switch (_selectedKernelType)
            {
                case FilterKernelType.Blur:
                    // 3x3 Average Blur (Sum=1)
                    KernelData = new float[] {
                        1/9f, 1/9f, 1/9f,
                        1/9f, 1/9f, 1/9f,
                        1/9f, 1/9f, 1/9f
                    };
                    KernelInfo = "[[1/9, 1/9, 1/9]\n [1/9, 1/9, 1/9]\n [1/9, 1/9, 1/9]]";
                    DDepthInfo = "CV_8U (-1)";
                    break;

                case FilterKernelType.Edge:
                    // Strong Edge (Sum=0, 8-neighbors)
                    // 대각선 방향까지 포함하여 8방향 엣지를 검출합니다.
                    KernelData = new float[] {
                         -1, -1, -1,
                         -1,  8, -1,
                         -1, -1, -1
                    };
                    KernelInfo = "[[-1, -1, -1]\n [-1,  8, -1]\n [-1, -1, -1]]";
                    DDepthInfo = "CV_16S"; // 음수 표현 필요
                    break;

                case FilterKernelType.Sharpen:
                    // Strong Sharpening (Sum=1, 8-neighbors)
                    // 8방향의 데이터를 뺌으로써 더욱 날카로운 느낌을 줍니다.
                    KernelData = new float[] {
                        -1, -1, -1,
                        -1,  9, -1,
                        -1, -1, -1
                    };
                    KernelInfo = "[[-1, -1, -1]\n [-1,  9, -1]\n [-1, -1, -1]]";
                    DDepthInfo = "CV_8U (-1)";
                    break;
            }
        }
    }

    // Auto Filter Parameters
    public enum AutoFilterType
    {
        AverageBlur,        // Cv2.Blur
        BoxFilter,          // Cv2.BoxFilter
        GaussianBlur,       // Cv2.GaussianBlur
        MedianBlur,         // Cv2.MedianBlur
        BilateralFilter     // Cv2.BilateralFilter
    }

    public class AutoFilterParams : AlgorithmParameters
    {
        private AutoFilterType _selectedFilterType = AutoFilterType.AverageBlur;
        public AutoFilterType SelectedFilterType
        {
            get => _selectedFilterType;
            set
            {
                if (_selectedFilterType == value) return;

                _selectedFilterType = value;
                OnPropertyChanged();
            }
        }

        // Kernel Size (for Blur, BoxFilter, GaussianBlur, MedianBlur)
        private int _kernelSize = 3;
        public int KernelSize
        {
            get => _kernelSize;
            set
            {
                if(value == _kernelSize) return;

                // 커널 크기는 홀수만 허용 (3,5,7,...)
                if (value % 2 == 0) value++;
                if (value < 1) value = 1;

                _kernelSize = value;
                OnPropertyChanged();
            }
        }

        // Gaussian Blur 전용.
        private double _sigmaX = 1.0;
        public double SigmaX
        {
            get => _sigmaX;
            set
            {
                if (_sigmaX == value) return;

                _sigmaX = value;
                OnPropertyChanged();
            }
        }

        private double _sigmaY = 0.0;
        public double SigmaY
        {
            get => _sigmaY;
            set
            {
                if (_sigmaY == value) return;

                _sigmaY = value;
                OnPropertyChanged();
            }
        }

        // Bilateral Filter 전용
        private int _diameter = 9; // 필터링에 사용될 이웃 픽셀의 지름 (음수면 sigmaSpace로 계산)
        public int Diameter
        {
            get => _diameter;
            set 
            {
                if (_diameter == value) return; 

                _diameter = value; 
                OnPropertyChanged(); 
            }
        }

        private double _sigmaColor = 75.0; // 색공간 표준편차 (클수록 색 차이가 큰 픽셀도 섞임)
        public double SigmaColor
        {
            get => _sigmaColor;
            set 
            {
                if (_sigmaColor == value) return; 
                
                _sigmaColor = value; 
                OnPropertyChanged();
            }
        }

        private double _sigmaSpace = 75.0; // 좌표공간 표준편차 (클수록 멀리 있는 픽셀도 영향을 줌)
        public double SigmaSpace
        {
            get => _sigmaSpace;
            set 
            {
                if (_sigmaSpace == value) return; 

                _sigmaSpace = value; 
                OnPropertyChanged();
            }
        }

        public List<AutoFilterType> FilterTypeSource { get; } = Enum.GetValues(typeof(AutoFilterType))
            .Cast<AutoFilterType>()
            .ToList();

    }

    public enum EdgeDetectionType
    {
        BasicDifferential,  // 기본 미분
        Roberts,            // Roberts 교차 미분
        Prewitt,            // Prewitt 미분
        Sobel,              // Sobel 미분
        Scharr,             // Scharr 미분
        Laplacian,           // 라플라시안
        Canny               // 캐니 엣지 검출
    }

    public class EdgeDetectionParams : AlgorithmParameters
    {
        private EdgeDetectionType _selectedType = EdgeDetectionType.BasicDifferential;
        public EdgeDetectionType SelectedType
        {
            get => _selectedType;
            set 
            {
                if (_selectedType == value) return; 

                _selectedType = value; 
                OnPropertyChanged();
            }
        }

        // 공통: 커널 크기 (Sobel, Scharr, Laplacian, Canny용)
        private int _ksize = 3;
        public int KSize
        {
            get => _ksize;
            set
            {
                // Sobel, Laplacian 등은 홀수만 가능 (1, 3, 5, 7)
                if (value % 2 == 0) value++;
                if (value < 1) value = 1;
                if (value > 7) value = 7;

                if (_ksize == value) return; 

                _ksize = value; 
                OnPropertyChanged();
            }
        }

        // Canny 전용: Threshold1 (낮은 임계값)
        private double _cannyTh1 = 50;
        public double CannyTh1
        {
            get => _cannyTh1;
            set 
            {
                if (_cannyTh1 == value) return; 
                
                _cannyTh1 = value; 
                OnPropertyChanged();
            }
        }

        // Canny 전용: Threshold2 (높은 임계값)
        private double _cannyTh2 = 150;
        public double CannyTh2
        {
            get => _cannyTh2;
            set 
            {
                if (_cannyTh2 == value) return; 

                _cannyTh2 = value; 
                OnPropertyChanged();
            }
        }

        // Sobel/Laplacian 전용: Scale
        private double _scale = 1.0;
        public double Scale
        {
            get => _scale;
            set
            {
                if (_scale == value) return;

                _scale = value;
                OnPropertyChanged();
            }
        }

        // Sobel/Laplacian 전용: Delta
        private double _delta = 0.0;
        public double Delta
        {
            get => _delta;
            set 
            {
                if (_delta == value) return;

                _delta = value; 
                OnPropertyChanged();
            }
        }

        public List<EdgeDetectionType> EdgeTypeSource { get; } = Enum.GetValues(typeof(EdgeDetectionType))
            .Cast<EdgeDetectionType>()
            .ToList();
    }

    // 모폴로지 연산 종류 열거형
    public enum MorphologyType
    {
        Erode,      // 침식
        Dilate,     // 팽창
        Opening,    // 열림
        Closing,    // 닫힘
        Gradient,   // 그레디언트 (팽창 - 침식)
        TopHat,     // 탑햇 (원본 - 열림)
        BlackHat    // 블랙햇 (닫힘 - 원본)
    }

    // 모폴로지 연산을 위한 파라미터 클래스
    public class MorphologyParams : AlgorithmParameters
    {
        private MorphologyType _selectedType = MorphologyType.Erode;
        public MorphologyType SelectedType
        {
            get => _selectedType;
            set 
            {
                if (_selectedType == value) return; 
                
                _selectedType = value; 
                OnPropertyChanged();
            }
        }

        // 커널 모양 (사각형, 십자형, 타원형)
        private MorphShapes _kernelShape = MorphShapes.Rect;
        public MorphShapes KernelShape
        {
            get => _kernelShape;
            set 
            {
                if (_kernelShape == value) return; 
                
                _kernelShape = value; 
                OnPropertyChanged(); 
            }
        }

        // 커널 크기
        private int _kernelSize = 3;
        public int KernelSize
        {
            get => _kernelSize;
            set
            {
                if (value < 1) value = 1;

                if (_kernelSize == value) return; 

                _kernelSize = value; 
                OnPropertyChanged();
            }
        }

        // 반복 횟수
        private int _iterations = 1;
        public int Iterations
        {
            get => _iterations;
            set
            {
                if (value < 1) value = 1;

                if (_iterations == value) return; 

                _iterations = value; 
                OnPropertyChanged();
            }
        }

        public List<MorphologyType> MorphTypeSource { get; } = Enum.GetValues(typeof(MorphologyType))
            .Cast<MorphologyType>()
            .ToList();
        public List<MorphShapes> KernelShapeSource { get; } = Enum.GetValues(typeof(MorphShapes))
            .Cast<MorphShapes>()
            .ToList();
    }

    // 이미지 피라미드 연산 종류
    public enum ImagePyramidType
    {
        GaussianDown,   // 축소 (PyrDown)
        GaussianUp,     // 확대 (PyrUp)
        Laplacian       // 라플라시안 (Original - PyrUp(PyrDown))
    }

    // 이미지 피라미드 파라미터 클래스
    public class ImagePyramidParams : AlgorithmParameters
    {
        private ImagePyramidType _selectedType = ImagePyramidType.GaussianDown;
        public ImagePyramidType SelectedType
        {
            get => _selectedType;
            set 
            {
                if (_selectedType == value) return; 

                _selectedType = value; 
                OnPropertyChanged();
            }
        }

        private BorderTypes _borderType = BorderTypes.Reflect101;
        public BorderTypes BorderType
        {
            get => _borderType;
            set 
            {
                if (_borderType == value) return; 

                _borderType = value; 
                OnPropertyChanged();
            }
        }

        public List<ImagePyramidType> PyramidTypeSource { get; } = Enum.GetValues(typeof(ImagePyramidType)).Cast<ImagePyramidType>().ToList();

        // C sharp 에서는 Default Reflect 101 만 지원
        //public List<BorderTypes> BorderTypeSource { get; } = Enum.GetValues(typeof(BorderTypes)).Cast<BorderTypes>().ToList();

        // [해결] Cv2.PyrDown/Up은 오직 BorderTypes.Reflect101(Default) 만 지원합니다.
        // 다른 타입을 선택하여 발생하는 예외를 방지하기 위해 지원되는 타입만 리스트에 담습니다.
        public List<BorderTypes> BorderTypeSource { get; } = new List<BorderTypes>
        {
            BorderTypes.Reflect101
        };
    }

    // Contour Detection (외곽선 검출 및 영역 분할) 파라미터 클래스 (#34)
    public class ContourDetectionParams : AlgorithmParameters
    {
        private RetrievalModes _retrievalMode = RetrievalModes.Tree;
        public RetrievalModes RetrievalMode
        {
            get => _retrievalMode;
            set
            {
                if (_retrievalMode == value) return;

                _retrievalMode = value;
                OnPropertyChanged();
            }
        }

        private ContourApproximationModes _approxMethod = ContourApproximationModes.ApproxSimple;
        public ContourApproximationModes ApproxMethod
        {
            get => _approxMethod;
            set
            {
                if (_approxMethod == value) return;

                _approxMethod = value;
                OnPropertyChanged();
            }
        }

        // 전처리 이진화 임계값 (0 ~ 255)
        private double _thresholdValue = 128;
        public double ThresholdValue
        {
            get => _thresholdValue;
            set
            {
                if (_thresholdValue == value) return;

                _thresholdValue = value;
                OnPropertyChanged();
            }
        }

        // 밝은 배경에 어두운 객체일 때 이진화 반전 (BinaryInv) 여부
        private bool _invertBinary = false;
        public bool InvertBinary
        {
            get => _invertBinary;
            set
            {
                if (_invertBinary == value) return;

                _invertBinary = value;
                OnPropertyChanged();
            }
        }

        // 노이즈 제거를 위한 최소 외곽선 면적 필터
        private int _minArea = 100;
        public int MinArea
        {
            get => _minArea;
            set
            {
                if (value < 0) value = 0;
                if (_minArea == value) return;

                _minArea = value;
                OnPropertyChanged();
            }
        }

        // 외곽선 그리기 두께
        private int _thickness = 2;
        public int Thickness
        {
            get => _thickness;
            set
            {
                if (value < 1) value = 1;
                if (_thickness == value) return;

                _thickness = value;
                OnPropertyChanged();
            }
        }

        // Bounding Box (바운딩 박스) 및 라벨 표시 여부
        private bool _showBoundingBox = true;
        public bool ShowBoundingBox
        {
            get => _showBoundingBox;
            set
            {
                if (_showBoundingBox == value) return;

                _showBoundingBox = value;
                OnPropertyChanged();
            }
        }

        // FloodFill / ConnectedComponents 전용 모드 제외한 표준 FindContours 검색 모드 목록
        public List<RetrievalModes> RetrievalModeSource { get; } = new List<RetrievalModes>
        {
            RetrievalModes.External,
            RetrievalModes.List,
            RetrievalModes.CComp,
            RetrievalModes.Tree
        };

        public List<ContourApproximationModes> ApproxMethodSource { get; } = Enum.GetValues(typeof(ContourApproximationModes))
            .Cast<ContourApproximationModes>()
            .ToList();
    }

    // Connected Components / Blob Labeling (연결 성분 레이블링 및 블롭 분석) 파라미터 클래스 (#35)
    public class ConnectedComponentsParams : AlgorithmParameters
    {
        // 픽셀 연결성 (Connectivity4: 상하좌우 4방향, Connectivity8: 대각선 포함 8방향)
        private PixelConnectivity _connectivity = PixelConnectivity.Connectivity8;
        public PixelConnectivity Connectivity
        {
            get => _connectivity;
            set
            {
                if (_connectivity == value) return;

                _connectivity = value;
                OnPropertyChanged();
            }
        }

        // 전처리 이진화 임계값 (0 ~ 255)
        private double _thresholdValue = 128;
        public double ThresholdValue
        {
            get => _thresholdValue;
            set
            {
                if (_thresholdValue == value) return;

                _thresholdValue = value;
                OnPropertyChanged();
            }
        }

        // 밝은 배경에 어두운 객체일 때 이진화 반전 (BinaryInv) 여부
        private bool _invertBinary = false;
        public bool InvertBinary
        {
            get => _invertBinary;
            set
            {
                if (_invertBinary == value) return;

                _invertBinary = value;
                OnPropertyChanged();
            }
        }

        // 노이즈 제거를 위한 최소 블롭 픽셀 면적 필터 (CC_STAT_AREA)
        private int _minArea = 100;
        public int MinArea
        {
            get => _minArea;
            set
            {
                if (value < 0) value = 0;
                if (_minArea == value) return;

                _minArea = value;
                OnPropertyChanged();
            }
        }

        // 각 라벨(Blob) 영역을 고유 색상으로 색칠하여 영역 분할 시각화할지 여부
        private bool _colorizeBlobs = true;
        public bool ColorizeBlobs
        {
            get => _colorizeBlobs;
            set
            {
                if (_colorizeBlobs == value) return;

                _colorizeBlobs = value;
                OnPropertyChanged();
            }
        }

        // 바운딩 박스, 무게중심(Centroid) 십자 마커 및 라벨/면적 정보 표시 여부
        private bool _showStatsAndCentroid = true;
        public bool ShowStatsAndCentroid
        {
            get => _showStatsAndCentroid;
            set
            {
                if (_showStatsAndCentroid == value) return;

                _showStatsAndCentroid = value;
                OnPropertyChanged();
            }
        }

        public List<PixelConnectivity> ConnectivitySource { get; } = new List<PixelConnectivity>
        {
            PixelConnectivity.Connectivity4,
            PixelConnectivity.Connectivity8
        };
    }

    // Watershed 알고리즘 단계별 시각화 모드 (#36)
    public enum WatershedDisplayMode
    {
        WatershedResult,        // 최종 Watershed 분할 결과 (영역별 컬러 오버레이 + 경계선 표시)
        DistanceTransform,      // 거리 변환 (Cv2.DistanceTransform) 맵 시각화
        SureForegroundMarkers   // 확실한 전경 씨앗 마커(Seed) 및 불확실 영역(Unknown) 시각화
    }

    // Watershed Segmentation (거리 변환 및 마커 기반 분수령 영역 분할) 파라미터 클래스 (#36)
    public class WatershedParams : AlgorithmParameters
    {
        // 단계별 결과 확인을 위한 화면 표시 모드
        private WatershedDisplayMode _displayMode = WatershedDisplayMode.WatershedResult;
        public WatershedDisplayMode DisplayMode
        {
            get => _displayMode;
            set
            {
                if (_displayMode == value) return;

                _displayMode = value;
                OnPropertyChanged();
            }
        }

        // 전처리 이진화 임계값 (0 ~ 255)
        private double _thresholdValue = 128;
        public double ThresholdValue
        {
            get => _thresholdValue;
            set
            {
                if (_thresholdValue == value) return;

                _thresholdValue = value;
                OnPropertyChanged();
            }
        }

        // 밝은 배경에 어두운 객체일 때 이진화 반전 (BinaryInv) 여부
        private bool _invertBinary = false;
        public bool InvertBinary
        {
            get => _invertBinary;
            set
            {
                if (_invertBinary == value) return;

                _invertBinary = value;
                OnPropertyChanged();
            }
        }

        // 거리 변환(Distance Transform) 최대값 대비 확실한 전경(Sure Foreground Seed) 임계 비율 (0.05 ~ 0.90)
        private double _distanceThresholdRatio = 0.35;
        public double DistanceThresholdRatio
        {
            get => _distanceThresholdRatio;
            set
            {
                if (value < 0.05) value = 0.05;
                if (value > 0.95) value = 0.95;
                if (Math.Abs(_distanceThresholdRatio - value) < 0.001) return;

                _distanceThresholdRatio = value;
                OnPropertyChanged();
            }
        }

        // 노이즈 제거 및 배경 팽창(Dilate)을 위한 모폴로지 커널 크기 (홀수: 1, 3, 5, 7...)
        private int _morphKernelSize = 3;
        public int MorphKernelSize
        {
            get => _morphKernelSize;
            set
            {
                if (value < 1) value = 1;
                if (value % 2 == 0) value += 1;
                if (_morphKernelSize == value) return;

                _morphKernelSize = value;
                OnPropertyChanged();
            }
        }

        // 분할된 각 마커 영역의 바운딩 박스 및 라벨 번호 표시 여부
        private bool _showRegionLabels = true;
        public bool ShowRegionLabels
        {
            get => _showRegionLabels;
            set
            {
                if (_showRegionLabels == value) return;

                _showRegionLabels = value;
                OnPropertyChanged();
            }
        }

        public List<WatershedDisplayMode> DisplayModeSource { get; } = Enum.GetValues(typeof(WatershedDisplayMode))
            .Cast<WatershedDisplayMode>()
            .ToList();
    }

    // GrabCut & K-Means 색상/기계학습 기반 영역 분할 알고리즘 선택 열거형 (#37)
    public enum ColorSegmentationMethod
    {
        KMeansClustering,   // Cv2.Kmeans 기반 K-평균 색상 군집화 영역 분할
        GrabCutRect         // Cv2.GrabCut 기반 사각형 ROI 전경(Foreground) 분리 추출
    }

    // GrabCut & K-Means Segmentation 파라미터 클래스 (#37)
    public class GrabCutKMeansParams : AlgorithmParameters
    {
        private ColorSegmentationMethod _selectedMethod = ColorSegmentationMethod.KMeansClustering;
        public ColorSegmentationMethod SelectedMethod
        {
            get => _selectedMethod;
            set
            {
                if (_selectedMethod == value) return;

                _selectedMethod = value;
                OnPropertyChanged();
            }
        }

        // [K-Means 옵션] 군집(Cluster) 개수 K (2 ~ 12)
        private int _clusterCountK = 4;
        public int ClusterCountK
        {
            get => _clusterCountK;
            set
            {
                if (value < 2) value = 2;
                if (value > 16) value = 16;
                if (_clusterCountK == value) return;

                _clusterCountK = value;
                OnPropertyChanged();
            }
        }

        // [K-Means 옵션] 초기 중심점 탐색 반복 시도 횟수 (1 ~ 10)
        private int _attempts = 3;
        public int Attempts
        {
            get => _attempts;
            set
            {
                if (value < 1) value = 1;
                if (value > 10) value = 10;
                if (_attempts == value) return;

                _attempts = value;
                OnPropertyChanged();
            }
        }

        // [GrabCut 옵션] GMM 및 Graph-Cut 반복 횟수 (1 ~ 10)
        private int _grabCutIterations = 5;
        public int GrabCutIterations
        {
            get => _grabCutIterations;
            set
            {
                if (value < 1) value = 1;
                if (value > 10) value = 10;
                if (_grabCutIterations == value) return;

                _grabCutIterations = value;
                OnPropertyChanged();
            }
        }

        // [GrabCut 옵션] 이미지 가장자리 대비 전경 사각형(Rect) 여백 비율 (5% ~ 40%)
        private int _roiMarginPercent = 12;
        public int RoiMarginPercent
        {
            get => _roiMarginPercent;
            set
            {
                if (value < 2) value = 2;
                if (value > 45) value = 45;
                if (_roiMarginPercent == value) return;

                _roiMarginPercent = value;
                OnPropertyChanged();
            }
        }

        // [GrabCut 옵션] 결과 영상 위에 초기 지정 사각형(Rect) 표시 여부
        private bool _showGrabCutRect = true;
        public bool ShowGrabCutRect
        {
            get => _showGrabCutRect;
            set
            {
                if (_showGrabCutRect == value) return;

                _showGrabCutRect = value;
                OnPropertyChanged();
            }
        }

        public List<ColorSegmentationMethod> MethodSource { get; } = Enum.GetValues(typeof(ColorSegmentationMethod))
            .Cast<ColorSegmentationMethod>()
            .ToList();
    }

    // 표준 허프 선 변환 (Standard Hough Line Transform) 파라미터 클래스 (#38)
    public class HoughLineParams : AlgorithmParameters
    {
        private double _cannyThreshold1 = 50;
        public double CannyThreshold1
        {
            get => _cannyThreshold1;
            set
            {
                if (value < 5) value = 5;
                if (value > 250) value = 250;
                if (Math.Abs(_cannyThreshold1 - value) < 0.001) return;

                _cannyThreshold1 = value;
                OnPropertyChanged();
            }
        }

        private double _cannyThreshold2 = 150;
        public double CannyThreshold2
        {
            get => _cannyThreshold2;
            set
            {
                if (value < 10) value = 10;
                if (value > 300) value = 300;
                if (Math.Abs(_cannyThreshold2 - value) < 0.001) return;

                _cannyThreshold2 = value;
                OnPropertyChanged();
            }
        }

        // 극좌표 거리 해상도 rho (픽셀 단위)
        private double _rho = 1.0;
        public double Rho
        {
            get => _rho;
            set
            {
                if (value < 0.5) value = 0.5;
                if (value > 5.0) value = 5.0;
                if (Math.Abs(_rho - value) < 0.001) return;

                _rho = value;
                OnPropertyChanged();
            }
        }

        // 극좌표 각도 해상도 theta (도 단위, 내부에서 라디안으로 변환)
        private double _thetaDegrees = 1.0;
        public double ThetaDegrees
        {
            get => _thetaDegrees;
            set
            {
                if (value < 0.5) value = 0.5;
                if (value > 5.0) value = 5.0;
                if (Math.Abs(_thetaDegrees - value) < 0.001) return;

                _thetaDegrees = value;
                OnPropertyChanged();
            }
        }

        // 누적 배열(Accumulator) 직선 판정 투표 임계값
        private int _threshold = 160;
        public int Threshold
        {
            get => _threshold;
            set
            {
                if (value < 20) value = 20;
                if (value > 400) value = 400;
                if (_threshold == value) return;

                _threshold = value;
                OnPropertyChanged();
            }
        }

        // 다중 스케일 허프 변환 거리/각도 제수 (0이면 기본 단일 스케일)
        private double _srn = 0.0;
        public double Srn
        {
            get => _srn;
            set
            {
                if (value < 0.0) value = 0.0;
                if (value > 5.0) value = 5.0;
                if (Math.Abs(_srn - value) < 0.001) return;

                _srn = value;
                OnPropertyChanged();
            }
        }

        private double _stn = 0.0;
        public double Stn
        {
            get => _stn;
            set
            {
                if (value < 0.0) value = 0.0;
                if (value > 5.0) value = 5.0;
                if (Math.Abs(_stn - value) < 0.001) return;

                _stn = value;
                OnPropertyChanged();
            }
        }

        // 검출 각도 하한/상한 (도 단위: 0° ~ 180°)
        private double _minThetaDegrees = 0.0;
        public double MinThetaDegrees
        {
            get => _minThetaDegrees;
            set
            {
                if (value < 0.0) value = 0.0;
                if (value > 180.0) value = 180.0;
                if (Math.Abs(_minThetaDegrees - value) < 0.001) return;

                _minThetaDegrees = value;
                OnPropertyChanged();
            }
        }

        private double _maxThetaDegrees = 180.0;
        public double MaxThetaDegrees
        {
            get => _maxThetaDegrees;
            set
            {
                if (value < 0.0) value = 0.0;
                if (value > 180.0) value = 180.0;
                if (Math.Abs(_maxThetaDegrees - value) < 0.001) return;

                _maxThetaDegrees = value;
                OnPropertyChanged();
            }
        }

        // 결과 배경으로 Canny 엣지 영상을 표시할지 여부
        private bool _showCannyEdges = false;
        public bool ShowCannyEdges
        {
            get => _showCannyEdges;
            set
            {
                if (_showCannyEdges == value) return;

                _showCannyEdges = value;
                OnPropertyChanged();
            }
        }
    }

    // 확률적 허프 선 변환 (Probabilistic Hough Line Transform) 파라미터 클래스 (#39)
    public class HoughLinesPParams : AlgorithmParameters
    {
        private double _cannyThreshold1 = 50;
        public double CannyThreshold1
        {
            get => _cannyThreshold1;
            set
            {
                if (value < 5) value = 5;
                if (value > 250) value = 250;
                if (Math.Abs(_cannyThreshold1 - value) < 0.001) return;

                _cannyThreshold1 = value;
                OnPropertyChanged();
            }
        }

        private double _cannyThreshold2 = 150;
        public double CannyThreshold2
        {
            get => _cannyThreshold2;
            set
            {
                if (value < 10) value = 10;
                if (value > 300) value = 300;
                if (Math.Abs(_cannyThreshold2 - value) < 0.001) return;

                _cannyThreshold2 = value;
                OnPropertyChanged();
            }
        }

        private double _rho = 1.0;
        public double Rho
        {
            get => _rho;
            set
            {
                if (value < 0.5) value = 0.5;
                if (value > 5.0) value = 5.0;
                if (Math.Abs(_rho - value) < 0.001) return;

                _rho = value;
                OnPropertyChanged();
            }
        }

        private double _thetaDegrees = 1.0;
        public double ThetaDegrees
        {
            get => _thetaDegrees;
            set
            {
                if (value < 0.5) value = 0.5;
                if (value > 5.0) value = 5.0;
                if (Math.Abs(_thetaDegrees - value) < 0.001) return;

                _thetaDegrees = value;
                OnPropertyChanged();
            }
        }

        private int _threshold = 60;
        public int Threshold
        {
            get => _threshold;
            set
            {
                if (value < 10) value = 10;
                if (value > 300) value = 300;
                if (_threshold == value) return;

                _threshold = value;
                OnPropertyChanged();
            }
        }

        // 선분으로 인정할 최소 길이 (px)
        private double _minLineLength = 50.0;
        public double MinLineLength
        {
            get => _minLineLength;
            set
            {
                if (value < 5.0) value = 5.0;
                if (value > 300.0) value = 300.0;
                if (Math.Abs(_minLineLength - value) < 0.001) return;

                _minLineLength = value;
                OnPropertyChanged();
            }
        }

        // 동일 선분으로 병합할 최대 끊김 간격 (px)
        private double _maxLineGap = 10.0;
        public double MaxLineGap
        {
            get => _maxLineGap;
            set
            {
                if (value < 0.0) value = 0.0;
                if (value > 150.0) value = 150.0;
                if (Math.Abs(_maxLineGap - value) < 0.001) return;

                _maxLineGap = value;
                OnPropertyChanged();
            }
        }

        // 검출된 선분의 시작점(P1)과 끝점(P2) 마커 표시 여부
        private bool _drawEndpoints = true;
        public bool DrawEndpoints
        {
            get => _drawEndpoints;
            set
            {
                if (_drawEndpoints == value) return;

                _drawEndpoints = value;
                OnPropertyChanged();
            }
        }

        private bool _showCannyEdges = false;
        public bool ShowCannyEdges
        {
            get => _showCannyEdges;
            set
            {
                if (_showCannyEdges == value) return;

                _showCannyEdges = value;
                OnPropertyChanged();
            }
        }
    }

    // 허프 원 변환 알고리즘 모드 선택 열거형 (#40)
    public enum HoughCircleMethod
    {
        Gradient,       // 표준 Hough Gradient (2단계 중심 투표 + 반지름 히스토그램)
        GradientAlt     // 개선된 Hough Gradient Alt (Scharr 미분 + 원형도 기반, 더 높은 정확도)
    }

    // 허프 원 변환 (Hough Circle Transform) 파라미터 클래스 (#40)
    public class HoughCircleParams : AlgorithmParameters
    {
        private HoughCircleMethod _method = HoughCircleMethod.Gradient;
        public HoughCircleMethod Method
        {
            get => _method;
            set
            {
                if (_method == value) return;

                _method = value;
                OnPropertyChanged();
            }
        }

        // 누적기 해상도 반비례율 dp (1.0 = 원본 해상도, 2.0 = 절반 해상도)
        private double _dp = 1.2;
        public double Dp
        {
            get => _dp;
            set
            {
                if (value < 1.0) value = 1.0;
                if (value > 3.0) value = 3.0;
                if (Math.Abs(_dp - value) < 0.001) return;

                _dp = value;
                OnPropertyChanged();
            }
        }

        // 검출된 원 중심 간 최소 거리 (px)
        private double _minDist = 30.0;
        public double MinDist
        {
            get => _minDist;
            set
            {
                if (value < 5.0) value = 5.0;
                if (value > 200.0) value = 200.0;
                if (Math.Abs(_minDist - value) < 0.001) return;

                _minDist = value;
                OnPropertyChanged();
            }
        }

        // 내부 Canny 엣지 검출기의 상한 임계값 (하한은 자동 param1/2)
        private double _param1 = 100.0;
        public double Param1
        {
            get => _param1;
            set
            {
                if (value < 20.0) value = 20.0;
                if (value > 300.0) value = 300.0;
                if (Math.Abs(_param1 - value) < 0.001) return;

                _param1 = value;
                OnPropertyChanged();
            }
        }

        // [Gradient 모드] 원 중심 누적 투표 임계값 (작을수록 많은 원 검출)
        private double _param2 = 30.0;
        public double Param2
        {
            get => _param2;
            set
            {
                if (value < 5.0) value = 5.0;
                if (value > 150.0) value = 150.0;
                if (Math.Abs(_param2 - value) < 0.001) return;

                _param2 = value;
                OnPropertyChanged();
            }
        }

        // [GradientAlt 모드] 원형 완성도 임계값 (0.50 ~ 0.99, 1.0에 가까울수록 완벽한 원만 검출)
        private double _gradientAltPerfectness = 0.85;
        public double GradientAltPerfectness
        {
            get => _gradientAltPerfectness;
            set
            {
                if (value < 0.50) value = 0.50;
                if (value > 0.99) value = 0.99;
                if (Math.Abs(_gradientAltPerfectness - value) < 0.001) return;

                _gradientAltPerfectness = value;
                OnPropertyChanged();
            }
        }

        // 검출할 원의 최소/최대 반지름 (0이면 제한 없음)
        private int _minRadius = 10;
        public int MinRadius
        {
            get => _minRadius;
            set
            {
                if (value < 0) value = 0;
                if (value > 200) value = 200;
                if (_minRadius == value) return;

                _minRadius = value;
                OnPropertyChanged();
            }
        }

        private int _maxRadius = 60;
        public int MaxRadius
        {
            get => _maxRadius;
            set
            {
                if (value < 0) value = 0;
                if (value > 300) value = 300;
                if (_maxRadius == value) return;

                _maxRadius = value;
                OnPropertyChanged();
            }
        }

        private bool _showCenterAndRadius = true;
        public bool ShowCenterAndRadius
        {
            get => _showCenterAndRadius;
            set
            {
                if (_showCenterAndRadius == value) return;

                _showCenterAndRadius = value;
                OnPropertyChanged();
            }
        }

        public List<HoughCircleMethod> MethodSource { get; } = Enum.GetValues(typeof(HoughCircleMethod))
            .Cast<HoughCircleMethod>()
            .ToList();
    }

    // 거리 변환 심화: 거리 메트릭 / 마스크 크기 / 출력 모드 열거형 (#41)
    public enum DistanceMetricType
    {
        L1_Manhattan,   // 맨해튼 거리 |x1-x2| + |y1-y2| (다이아몬드형 등고선)
        L2_Euclidean,   // 유클리드 거리 sqrt((x1-x2)^2 + (y1-y2)^2) (원형 등고선)
        C_Chebyshev     // 체비쇼프 거리 max(|x1-x2|, |y1-y2|) (정사각형 등고선)
    }

    public enum DistanceMaskOption
    {
        Mask3,
        Mask5,
        Precise
    }

    public enum DistanceOutputMode
    {
        DistanceMapJet, // 거리 맵 히트맵(Jet) + 등고선 비교
        VoronoiLabels,  // DistanceTransformWithLabels 기반 보로노이 다이어그램 분할
        MedialSkeleton  // 거리 변환 능선(Ridge) 기반 중심 골격화(Skeleton)
    }

    // 거리 변환 심화 (Distance Transform Deep-Dive) 파라미터 클래스 (#41)
    public class DistanceTransformParams : AlgorithmParameters
    {
        private DistanceMetricType _metric = DistanceMetricType.L2_Euclidean;
        public DistanceMetricType Metric
        {
            get => _metric;
            set { if (_metric == value) return; _metric = value; OnPropertyChanged(); }
        }

        private DistanceMaskOption _maskSize = DistanceMaskOption.Mask5;
        public DistanceMaskOption MaskSize
        {
            get => _maskSize;
            set { if (_maskSize == value) return; _maskSize = value; OnPropertyChanged(); }
        }

        private DistanceOutputMode _outputMode = DistanceOutputMode.DistanceMapJet;
        public DistanceOutputMode OutputMode
        {
            get => _outputMode;
            set { if (_outputMode == value) return; _outputMode = value; OnPropertyChanged(); }
        }

        private int _binaryThreshold = 50;
        public int BinaryThreshold
        {
            get => _binaryThreshold;
            set { _binaryThreshold = Math.Clamp(value, 10, 240); OnPropertyChanged(); }
        }

        private bool _invertBinary = false;
        public bool InvertBinary
        {
            get => _invertBinary;
            set { if (_invertBinary == value) return; _invertBinary = value; OnPropertyChanged(); }
        }

        // 거리 등고선 강조 간격 (0이면 연속 히트맵, >0이면 L1/L2/C 등고선 계단 표시)
        private int _contourStep = 14;
        public int ContourStep
        {
            get => _contourStep;
            set { _contourStep = Math.Clamp(value, 0, 40); OnPropertyChanged(); }
        }

        public List<DistanceMetricType> MetricSource { get; } = Enum.GetValues(typeof(DistanceMetricType)).Cast<DistanceMetricType>().ToList();
        public List<DistanceMaskOption> MaskSizeSource { get; } = Enum.GetValues(typeof(DistanceMaskOption)).Cast<DistanceMaskOption>().ToList();
        public List<DistanceOutputMode> OutputModeSource { get; } = Enum.GetValues(typeof(DistanceOutputMode)).Cast<DistanceOutputMode>().ToList();
    }

    // 연결 요소 레이블링 심화: 고속 CCL 알고리즘 선택 열거형 (#42)
    public enum CclAlgorithmOption
    {
        Default,
        BBDT_Grana,         // 블록 기반 결정 트리 (Grana et al.)
        Spaghetti_Bolelli,  // 최신 DAG 기반 초고속 알고리즘 (Bolelli et al.)
        SAUF_Wu             // Scan Array-based Union-Find (Wu et al.)
    }

    // 연결 요소 레이블링 심화 (CCL Algorithms & Shape Descriptors) 파라미터 클래스 (#42)
    public class ConnectedComponentsDeepParams : AlgorithmParameters
    {
        private CclAlgorithmOption _algorithm = CclAlgorithmOption.Spaghetti_Bolelli;
        public CclAlgorithmOption Algorithm
        {
            get => _algorithm;
            set { if (_algorithm == value) return; _algorithm = value; OnPropertyChanged(); }
        }

        private PixelConnectivity _connectivity = PixelConnectivity.Connectivity8;
        public PixelConnectivity Connectivity
        {
            get => _connectivity;
            set { if (_connectivity == value) return; _connectivity = value; OnPropertyChanged(); }
        }

        private int _thresholdValue = 128;
        public int ThresholdValue
        {
            get => _thresholdValue;
            set { _thresholdValue = Math.Clamp(value, 1, 254); OnPropertyChanged(); }
        }

        private bool _invertBinary = true;
        public bool InvertBinary
        {
            get => _invertBinary;
            set { if (_invertBinary == value) return; _invertBinary = value; OnPropertyChanged(); }
        }

        private int _minArea = 100;
        public int MinArea
        {
            get => _minArea;
            set { _minArea = Math.Clamp(value, 0, 10000); OnPropertyChanged(); }
        }

        // 면적 충실도 (Extent = Area / (W * H)) 필터 하한
        private double _minExtent = 0.0;
        public double MinExtent
        {
            get => _minExtent;
            set { _minExtent = Math.Round(Math.Clamp(value, 0.0, 1.0), 2); OnPropertyChanged(); }
        }

        // 종횡비 (Aspect Ratio = W / H) 필터 하한 / 상한
        private double _minAspectRatio = 0.0;
        public double MinAspectRatio
        {
            get => _minAspectRatio;
            set { _minAspectRatio = Math.Round(Math.Clamp(value, 0.0, 5.0), 2); OnPropertyChanged(); }
        }

        private double _maxAspectRatio = 5.0;
        public double MaxAspectRatio
        {
            get => _maxAspectRatio;
            set { _maxAspectRatio = Math.Round(Math.Clamp(value, 0.1, 10.0), 2); OnPropertyChanged(); }
        }

        private bool _showDescriptors = true;
        public bool ShowDescriptors
        {
            get => _showDescriptors;
            set { if (_showDescriptors == value) return; _showDescriptors = value; OnPropertyChanged(); }
        }

        public List<CclAlgorithmOption> AlgorithmSource { get; } = Enum.GetValues(typeof(CclAlgorithmOption)).Cast<CclAlgorithmOption>().ToList();
        public List<PixelConnectivity> ConnectivitySource { get; } = Enum.GetValues(typeof(PixelConnectivity)).Cast<PixelConnectivity>().ToList();
    }

    // 색 채우기 (Flood Fill): 비교 범위 모드 및 출력 모드 열거형 (#43)
    public enum FloodFillRangeMode
    {
        FixedRange,     // 시드 픽셀(초기값) 기준 고정 범위 비교 (FloodFillFlags.FixedRange)
        FloatingRange   // 바로 인접한 이웃 픽셀 기준 부동 범위 비교 (그라데이션 확장)
    }

    public enum FloodFillOutputMode
    {
        ColorFillOverlay, // 원본 영상에 지정 색상으로 채우기 + 시드/바운딩 박스 표시
        MaskOnlyBinary    // FloodFillFlags.MaskOnly 기반 (rows+2 x cols+2) 분할 마스크 추출
    }

    // 색 채우기 (Flood Fill Segmentation) 파라미터 클래스 (#43)
    public class FloodFillParams : AlgorithmParameters
    {
        private FloodFillRangeMode _rangeMode = FloodFillRangeMode.FixedRange;
        public FloodFillRangeMode RangeMode
        {
            get => _rangeMode;
            set { if (_rangeMode == value) return; _rangeMode = value; OnPropertyChanged(); }
        }

        private FloodFillOutputMode _outputMode = FloodFillOutputMode.ColorFillOverlay;
        public FloodFillOutputMode OutputMode
        {
            get => _outputMode;
            set { if (_outputMode == value) return; _outputMode = value; OnPropertyChanged(); }
        }

        private PixelConnectivity _connectivity = PixelConnectivity.Connectivity4;
        public PixelConnectivity Connectivity
        {
            get => _connectivity;
            set { if (_connectivity == value) return; _connectivity = value; OnPropertyChanged(); }
        }

        // 시드 포인트 위치 (이미지 너비/높이 대비 %)
        private int _seedXPercent = 25;
        public int SeedXPercent
        {
            get => _seedXPercent;
            set { _seedXPercent = Math.Clamp(value, 1, 99); OnPropertyChanged(); }
        }

        private int _seedYPercent = 20;
        public int SeedYPercent
        {
            get => _seedYPercent;
            set { _seedYPercent = Math.Clamp(value, 1, 99); OnPropertyChanged(); }
        }

        // 하한 / 상한 색상 허용 오차 (loDiff / upDiff)
        private int _loDiff = 18;
        public int LoDiff
        {
            get => _loDiff;
            set { _loDiff = Math.Clamp(value, 0, 100); OnPropertyChanged(); }
        }

        private int _upDiff = 18;
        public int UpDiff
        {
            get => _upDiff;
            set { _upDiff = Math.Clamp(value, 0, 100); OnPropertyChanged(); }
        }

        private bool _showSeedMarker = true;
        public bool ShowSeedMarker
        {
            get => _showSeedMarker;
            set { if (_showSeedMarker == value) return; _showSeedMarker = value; OnPropertyChanged(); }
        }

        public List<FloodFillRangeMode> RangeModeSource { get; } = Enum.GetValues(typeof(FloodFillRangeMode)).Cast<FloodFillRangeMode>().ToList();
        public List<FloodFillOutputMode> OutputModeSource { get; } = Enum.GetValues(typeof(FloodFillOutputMode)).Cast<FloodFillOutputMode>().ToList();
        public List<PixelConnectivity> ConnectivitySource { get; } = Enum.GetValues(typeof(PixelConnectivity)).Cast<PixelConnectivity>().ToList();
    }

    // 워터셰드 심화: 단계별 시각화 열거형 (#44)
    public enum WatershedDeepStage
    {
        MorphGradientMap,   // 모폴로지 그라디언트 지형도 (경계 능선)
        MarkerSeeds,        // 마커 제어 시드(Sure FG / Sure BG / Unknown)
        WatershedCounted    // 최종 워터셰드 분할 + 개별 객체 카운팅 번호
    }

    // 워터셰드 심화 (Gradient Watershed & Touching Objects) 파라미터 클래스 (#44)
    public class WatershedDeepParams : AlgorithmParameters
    {
        private WatershedDeepStage _displayStage = WatershedDeepStage.WatershedCounted;
        public WatershedDeepStage DisplayStage
        {
            get => _displayStage;
            set { if (_displayStage == value) return; _displayStage = value; OnPropertyChanged(); }
        }

        private bool _useMorphGradient = true;
        public bool UseMorphGradient
        {
            get => _useMorphGradient;
            set { if (_useMorphGradient == value) return; _useMorphGradient = value; OnPropertyChanged(); }
        }

        private bool _invertBinary = true;
        public bool InvertBinary
        {
            get => _invertBinary;
            set { if (_invertBinary == value) return; _invertBinary = value; OnPropertyChanged(); }
        }

        private int _morphKernelSize = 3;
        public int MorphKernelSize
        {
            get => _morphKernelSize;
            set
            {
                int v = Math.Clamp(value, 3, 9);
                if (v % 2 == 0) v++;
                _morphKernelSize = v;
                OnPropertyChanged();
            }
        }

        private int _openingIterations = 2;
        public int OpeningIterations
        {
            get => _openingIterations;
            set { _openingIterations = Math.Clamp(value, 1, 5); OnPropertyChanged(); }
        }

        private int _bgDilationIterations = 3;
        public int BgDilationIterations
        {
            get => _bgDilationIterations;
            set { _bgDilationIterations = Math.Clamp(value, 1, 6); OnPropertyChanged(); }
        }

        private double _fgDistRatio = 0.65;
        public double FgDistRatio
        {
            get => _fgDistRatio;
            set { _fgDistRatio = Math.Round(Math.Clamp(value, 0.20, 0.85), 2); OnPropertyChanged(); }
        }

        private bool _showObjectIndex = true;
        public bool ShowObjectIndex
        {
            get => _showObjectIndex;
            set { if (_showObjectIndex == value) return; _showObjectIndex = value; OnPropertyChanged(); }
        }

        public List<WatershedDeepStage> DisplayStageSource { get; } = Enum.GetValues(typeof(WatershedDeepStage)).Cast<WatershedDeepStage>().ToList();
    }

    // 그랩컷 심화: 2단계 파이프라인 시각화 열거형 (#45)
    public enum GrabCutDeepStage
    {
        Stage1_RectOnly,      // 1차 사각형 ROI(InitWithRect) 단독 추출
        Stage2_FourClassMask, // 4클래스 마스크(BGD/PR_BGD/PR_FGD/FGD) 및 보정 시드 확인
        Stage3_MaskRefined    // 2차 마스크 보정(InitWithMask) 최종 전경 추출
    }

    // 그랩컷 심화 (Interactive GrabCut with Mask Refinement) 파라미터 클래스 (#45)
    public class GrabCutDeepParams : AlgorithmParameters
    {
        private GrabCutDeepStage _displayStage = GrabCutDeepStage.Stage3_MaskRefined;
        public GrabCutDeepStage DisplayStage
        {
            get => _displayStage;
            set { if (_displayStage == value) return; _displayStage = value; OnPropertyChanged(); }
        }

        private int _roiXPercent = 10;
        public int RoiXPercent { get => _roiXPercent; set { _roiXPercent = Math.Clamp(value, 0, 80); OnPropertyChanged(); } }

        private int _roiYPercent = 14;
        public int RoiYPercent { get => _roiYPercent; set { _roiYPercent = Math.Clamp(value, 0, 80); OnPropertyChanged(); } }

        private int _roiWPercent = 76;
        public int RoiWPercent { get => _roiWPercent; set { _roiWPercent = Math.Clamp(value, 10, 100); OnPropertyChanged(); } }

        private int _roiHPercent = 85;
        public int RoiHPercent { get => _roiHPercent; set { _roiHPercent = Math.Clamp(value, 10, 100); OnPropertyChanged(); } }

        private int _rectIterations = 3;
        public int RectIterations { get => _rectIterations; set { _rectIterations = Math.Clamp(value, 1, 10); OnPropertyChanged(); } }

        private int _maskIterations = 3;
        public int MaskIterations { get => _maskIterations; set { _maskIterations = Math.Clamp(value, 1, 10); OnPropertyChanged(); } }

        // 2차 보정용 확실한 전경(GC_FGD=1) 및 배경(GC_BGD=0) 시드 위치 (%)
        private int _fgSeedXPercent = 43;
        public int FgSeedXPercent { get => _fgSeedXPercent; set { _fgSeedXPercent = Math.Clamp(value, 1, 99); OnPropertyChanged(); } }

        private int _fgSeedYPercent = 23;
        public int FgSeedYPercent { get => _fgSeedYPercent; set { _fgSeedYPercent = Math.Clamp(value, 1, 99); OnPropertyChanged(); } }

        private int _bgSeedXPercent = 25;
        public int BgSeedXPercent { get => _bgSeedXPercent; set { _bgSeedXPercent = Math.Clamp(value, 1, 99); OnPropertyChanged(); } }

        private int _bgSeedYPercent = 86;
        public int BgSeedYPercent { get => _bgSeedYPercent; set { _bgSeedYPercent = Math.Clamp(value, 1, 99); OnPropertyChanged(); } }

        private int _seedRadius = 18;
        public int SeedRadius { get => _seedRadius; set { _seedRadius = Math.Clamp(value, 4, 60); OnPropertyChanged(); } }

        private bool _showGuides = true;
        public bool ShowGuides { get => _showGuides; set { if (_showGuides == value) return; _showGuides = value; OnPropertyChanged(); } }

        public List<GrabCutDeepStage> DisplayStageSource { get; } = Enum.GetValues(typeof(GrabCutDeepStage)).Cast<GrabCutDeepStage>().ToList();
    }

    // 평균 이동 필터 (Mean Shift Filtering & Segmentation) 파라미터 클래스 (#46)
    public class MeanShiftParams : AlgorithmParameters
    {
        // 공간 윈도우 반경 (sp: Spatial Window Radius)
        private double _spatialRadius = 15.0;
        public double SpatialRadius
        {
            get => _spatialRadius;
            set { _spatialRadius = Math.Round(Math.Clamp(value, 3.0, 50.0), 1); OnPropertyChanged(); }
        }

        // 색상 윈도우 반경 (sr: Color Window Radius)
        private double _colorRadius = 30.0;
        public double ColorRadius
        {
            get => _colorRadius;
            set { _colorRadius = Math.Round(Math.Clamp(value, 5.0, 80.0), 1); OnPropertyChanged(); }
        }

        // 가우시안 피라미드 최대 레벨 (maxLevel: 0 ~ 3)
        private int _maxLevel = 2;
        public int MaxLevel
        {
            get => _maxLevel;
            set { _maxLevel = Math.Clamp(value, 0, 3); OnPropertyChanged(); }
        }

        // 평탄화된 영역의 경계선(Canny Edge) 오버레이 여부
        private bool _showSegmentEdges = false;
        public bool ShowSegmentEdges
        {
            get => _showSegmentEdges;
            set { if (_showSegmentEdges == value) return; _showSegmentEdges = value; OnPropertyChanged(); }
        }
    }

    // 이미지 모멘트와 주축 방향 각도 분석 (Image Moments & Orientation) 파라미터 클래스 (#47)
    public class ImageMomentsParams : AlgorithmParameters
    {
        private bool _useOtsu = true;
        public bool UseOtsu
        {
            get => _useOtsu;
            set { if (_useOtsu == value) return; _useOtsu = value; OnPropertyChanged(); }
        }

        private int _thresholdValue = 128;
        public int ThresholdValue
        {
            get => _thresholdValue;
            set { _thresholdValue = Math.Clamp(value, 1, 254); OnPropertyChanged(); }
        }

        private bool _invertBinary = true;
        public bool InvertBinary
        {
            get => _invertBinary;
            set { if (_invertBinary == value) return; _invertBinary = value; OnPropertyChanged(); }
        }

        private int _minArea = 2000;
        public int MinArea
        {
            get => _minArea;
            set { _minArea = Math.Clamp(value, 100, 100000); OnPropertyChanged(); }
        }

        private int _maxArea = 80000;
        public int MaxArea
        {
            get => _maxArea;
            set { _maxArea = Math.Clamp(value, 1000, 500000); OnPropertyChanged(); }
        }

        private int _axisLength = 100;
        public int AxisLength
        {
            get => _axisLength;
            set { _axisLength = Math.Clamp(value, 30, 220); OnPropertyChanged(); }
        }

        private bool _showPrincipalAxes = true;
        public bool ShowPrincipalAxes
        {
            get => _showPrincipalAxes;
            set { if (_showPrincipalAxes == value) return; _showPrincipalAxes = value; OnPropertyChanged(); }
        }

        private bool _showMomentInfo = true;
        public bool ShowMomentInfo
        {
            get => _showMomentInfo;
            set { if (_showMomentInfo == value) return; _showMomentInfo = value; OnPropertyChanged(); }
        }
    }

    // 최소 외접 도형 및 타원·직선 피팅: 표시 모드 열거형 (#48)
    public enum BoundingShapeMode
    {
        MinAreaRectVsAxisRect,  // 회전 최소 외접 사각형(MinAreaRect) vs 축 정렬 사각형(BoundingRect)
        CircleAndTriangle,      // 최소 외접원(MinEnclosingCircle) & 최소 외접 삼각형(MinEnclosingTriangle)
        FitEllipseAndLine,      // 최소자승 타원 피팅(FitEllipse) & 중심 직선 피팅(FitLine)
        AllCombined             // 모든 외접 도형 및 피팅 동시 비교
    }

    // 최소 외접 도형 및 타원·직선 피팅 (Bounding Shapes & Curve Fitting) 파라미터 클래스 (#48)
    public class BoundingShapesParams : AlgorithmParameters
    {
        private BoundingShapeMode _shapeMode = BoundingShapeMode.MinAreaRectVsAxisRect;
        public BoundingShapeMode ShapeMode
        {
            get => _shapeMode;
            set { if (_shapeMode == value) return; _shapeMode = value; OnPropertyChanged(); }
        }

        private int _thresholdValue = 220;
        public int ThresholdValue
        {
            get => _thresholdValue;
            set { _thresholdValue = Math.Clamp(value, 1, 254); OnPropertyChanged(); }
        }

        private bool _invertBinary = true;
        public bool InvertBinary
        {
            get => _invertBinary;
            set { if (_invertBinary == value) return; _invertBinary = value; OnPropertyChanged(); }
        }

        private int _minArea = 500;
        public int MinArea
        {
            get => _minArea;
            set { _minArea = Math.Clamp(value, 50, 50000); OnPropertyChanged(); }
        }

        private bool _showMeasurements = true;
        public bool ShowMeasurements
        {
            get => _showMeasurements;
            set { if (_showMeasurements == value) return; _showMeasurements = value; OnPropertyChanged(); }
        }

        public List<BoundingShapeMode> ShapeModeSource { get; } = Enum.GetValues(typeof(BoundingShapeMode)).Cast<BoundingShapeMode>().ToList();
    }

    // 다각형 근사화 및 볼록 껍질·오목 결함: 표시 모드 열거형 (#49)
    public enum PolygonConvexityMode
    {
        PolygonClassification, // ApproxPolyDP 기반 꼭짓점 추출 및 도형 자동 분류
        ConvexHullAndDefects,  // ConvexHull 및 ConvexityDefects 오목 결함 깊이 검출
        CombinedAll            // 다각형 분류 + 볼록 껍질 + 오목 결함 동시 표시
    }

    // 다각형 근사화 및 볼록 껍질·오목 결함 (Polygon Approx & Convexity Defects) 파라미터 클래스 (#49)
    public class PolygonConvexityParams : AlgorithmParameters
    {
        private PolygonConvexityMode _mode = PolygonConvexityMode.CombinedAll;
        public PolygonConvexityMode Mode
        {
            get => _mode;
            set { if (_mode == value) return; _mode = value; OnPropertyChanged(); }
        }

        private int _thresholdValue = 180;
        public int ThresholdValue
        {
            get => _thresholdValue;
            set { _thresholdValue = Math.Clamp(value, 1, 254); OnPropertyChanged(); }
        }

        private bool _invertBinary = true;
        public bool InvertBinary
        {
            get => _invertBinary;
            set { if (_invertBinary == value) return; _invertBinary = value; OnPropertyChanged(); }
        }

        // Douglas-Peucker 근사화 정밀도 비율 (epsilon = EpsilonRatio * ArcLength)
        private double _epsilonRatio = 0.02;
        public double EpsilonRatio
        {
            get => _epsilonRatio;
            set { _epsilonRatio = Math.Round(Math.Clamp(value, 0.005, 0.08), 3); OnPropertyChanged(); }
        }

        // 오목 결함(Convexity Defect) 최소 깊이 필터 (px)
        private double _minDefectDepthPx = 6.0;
        public double MinDefectDepthPx
        {
            get => _minDefectDepthPx;
            set { _minDefectDepthPx = Math.Round(Math.Clamp(value, 1.0, 60.0), 1); OnPropertyChanged(); }
        }

        private int _minArea = 400;
        public int MinArea
        {
            get => _minArea;
            set { _minArea = Math.Clamp(value, 50, 50000); OnPropertyChanged(); }
        }

        public List<PolygonConvexityMode> ModeSource { get; } = Enum.GetValues(typeof(PolygonConvexityMode)).Cast<PolygonConvexityMode>().ToList();
    }

    // 휴 모멘트 기반 형상 매칭: 유사도 계산 방식 열거형 (#50)
    public enum HuMatchMode
    {
        I1_ReciprocalLog, // ShapeMatchModes.I1: Σ |1/mA_i - 1/mB_i|
        I2_DirectLog,     // ShapeMatchModes.I2: Σ |mA_i - mB_i|
        I3_MaxRatio       // ShapeMatchModes.I3: max |mA_i - mB_i| / |mA_i|
    }

    // 휴 모멘트 기반 형상 매칭 (Hu Moments & Shape Matching) 파라미터 클래스 (#50)
    public class HuMomentsMatchParams : AlgorithmParameters
    {
        private HuMatchMode _matchMode = HuMatchMode.I1_ReciprocalLog;
        public HuMatchMode MatchMode
        {
            get => _matchMode;
            set { if (_matchMode == value) return; _matchMode = value; OnPropertyChanged(); }
        }

        // 기준 양품(Template)으로 사용할 객체 번호 (1부터 시작)
        private int _referenceIndex = 1;
        public int ReferenceIndex
        {
            get => _referenceIndex;
            set { _referenceIndex = Math.Clamp(value, 1, 20); OnPropertyChanged(); }
        }

        // 양품(OK) 판정 최대 형상 거리 임계값 (0에 가까울수록 동일 형상)
        private double _maxMatchDistance = 0.15;
        public double MaxMatchDistance
        {
            get => _maxMatchDistance;
            set { _maxMatchDistance = Math.Round(Math.Clamp(value, 0.01, 2.0), 2); OnPropertyChanged(); }
        }

        private int _thresholdValue = 180;
        public int ThresholdValue
        {
            get => _thresholdValue;
            set { _thresholdValue = Math.Clamp(value, 1, 254); OnPropertyChanged(); }
        }

        private bool _invertBinary = true;
        public bool InvertBinary
        {
            get => _invertBinary;
            set { if (_invertBinary == value) return; _invertBinary = value; OnPropertyChanged(); }
        }

        private int _minArea = 400;
        public int MinArea
        {
            get => _minArea;
            set { _minArea = Math.Clamp(value, 50, 50000); OnPropertyChanged(); }
        }

        public List<HuMatchMode> MatchModeSource { get; } = Enum.GetValues(typeof(HuMatchMode)).Cast<HuMatchMode>().ToList();
    }

    // 템플릿 매칭 및 다중 객체 검출(NMS): 모드 열거형 (#51)
    public enum TemplateMatchModeOption
    {
        CCoeffNormed, // 정규화 상관계수 (조명 변화에 가장 강건)
        CCorrNormed,  // 정규화 상호상관
        SqDiffNormed  // 정규화 제곱차 (0에 가까울수록 일치)
    }

    public enum TemplateDisplayMode
    {
        MultiDetectionNMS, // 임계값 + 비최대 억제(NMS) 다중 검출 결과
        ResponseHeatmap    // MatchTemplate 유사도 응답 맵(Jet 히트맵)
    }

    // 템플릿 매칭과 다중 객체 검출 (Template Matching & NMS) 파라미터 클래스 (#51)
    public class TemplateMatchingParams : AlgorithmParameters
    {
        private TemplateMatchModeOption _matchMode = TemplateMatchModeOption.CCoeffNormed;
        public TemplateMatchModeOption MatchMode { get => _matchMode; set { if (_matchMode == value) return; _matchMode = value; OnPropertyChanged(); } }

        private TemplateDisplayMode _displayMode = TemplateDisplayMode.MultiDetectionNMS;
        public TemplateDisplayMode DisplayMode { get => _displayMode; set { if (_displayMode == value) return; _displayMode = value; OnPropertyChanged(); } }

        private int _roiXPercent = 9;
        public int RoiXPercent { get => _roiXPercent; set { _roiXPercent = Math.Clamp(value, 0, 90); OnPropertyChanged(); } }

        private int _roiYPercent = 14;
        public int RoiYPercent { get => _roiYPercent; set { _roiYPercent = Math.Clamp(value, 0, 90); OnPropertyChanged(); } }

        private int _roiWPercent = 16;
        public int RoiWPercent { get => _roiWPercent; set { _roiWPercent = Math.Clamp(value, 4, 50); OnPropertyChanged(); } }

        private int _roiHPercent = 21;
        public int RoiHPercent { get => _roiHPercent; set { _roiHPercent = Math.Clamp(value, 4, 50); OnPropertyChanged(); } }

        private double _scoreThreshold = 0.80;
        public double ScoreThreshold { get => _scoreThreshold; set { _scoreThreshold = Math.Round(Math.Clamp(value, 0.30, 0.99), 2); OnPropertyChanged(); } }

        private double _nmsIouThreshold = 0.30;
        public double NmsIouThreshold { get => _nmsIouThreshold; set { _nmsIouThreshold = Math.Round(Math.Clamp(value, 0.05, 0.90), 2); OnPropertyChanged(); } }

        public List<TemplateMatchModeOption> MatchModeSource { get; } = Enum.GetValues(typeof(TemplateMatchModeOption)).Cast<TemplateMatchModeOption>().ToList();
        public List<TemplateDisplayMode> DisplayModeSource { get; } = Enum.GetValues(typeof(TemplateDisplayMode)).Cast<TemplateDisplayMode>().ToList();
    }

    // 해리스 코너 및 서브픽셀 코너 검출: 알고리즘 선택 열거형 (#52)
    public enum CornerDetectorMethod
    {
        Harris,            // Cv2.CornerHarris (고유값 응답 함수 R)
        ShiTomasi,         // Cv2.GoodFeaturesToTrack (min(λ1, λ2))
        ShiTomasi_SubPix   // GoodFeaturesToTrack + Cv2.CornerSubPix (소수점 정밀 보정)
    }

    // 해리스 코너 및 서브픽셀 코너 검출 (Harris, Shi-Tomasi & Sub-pixel) 파라미터 클래스 (#52)
    public class CornerDetectionParams : AlgorithmParameters
    {
        private CornerDetectorMethod _method = CornerDetectorMethod.ShiTomasi_SubPix;
        public CornerDetectorMethod Method { get => _method; set { if (_method == value) return; _method = value; OnPropertyChanged(); } }

        private int _maxCorners = 80;
        public int MaxCorners { get => _maxCorners; set { _maxCorners = Math.Clamp(value, 5, 500); OnPropertyChanged(); } }

        private double _qualityLevel = 0.04;
        public double QualityLevel { get => _qualityLevel; set { _qualityLevel = Math.Round(Math.Clamp(value, 0.01, 0.30), 2); OnPropertyChanged(); } }

        private double _minDistance = 20.0;
        public double MinDistance { get => _minDistance; set { _minDistance = Math.Round(Math.Clamp(value, 3.0, 80.0), 1); OnPropertyChanged(); } }

        private int _blockSize = 3;
        public int BlockSize { get => _blockSize; set { _blockSize = Math.Clamp(value, 2, 9); OnPropertyChanged(); } }

        private double _harrisK = 0.04;
        public double HarrisK { get => _harrisK; set { _harrisK = Math.Round(Math.Clamp(value, 0.01, 0.15), 3); OnPropertyChanged(); } }

        private int _subPixWinSize = 5;
        public int SubPixWinSize { get => _subPixWinSize; set { _subPixWinSize = Math.Clamp(value, 2, 15); OnPropertyChanged(); } }

        public List<CornerDetectorMethod> MethodSource { get; } = Enum.GetValues(typeof(CornerDetectorMethod)).Cast<CornerDetectorMethod>().ToList();
    }

    // 스케일·회전 불변 특징점 검출: 검출기 선택 열거형 (#53)
    public enum KeypointDetectorType
    {
        SIFT, // DoG 스케일 공간 극값 + 128차원 실수 기술자 (최고 정밀도)
        ORB,  // Oriented FAST + Rotated BRIEF (초고속 이진 특징점)
        FAST  // 16픽셀 원형 밝기 비교 초고속 코너 검출기
    }

    // 스케일·회전 불변 특징점 검출 (SIFT / ORB / FAST) 파라미터 클래스 (#53)
    public class KeypointDetectorParams : AlgorithmParameters
    {
        private KeypointDetectorType _detector = KeypointDetectorType.SIFT;
        public KeypointDetectorType Detector { get => _detector; set { if (_detector == value) return; _detector = value; OnPropertyChanged(); } }

        private int _maxFeatures = 200;
        public int MaxFeatures { get => _maxFeatures; set { _maxFeatures = Math.Clamp(value, 20, 2000); OnPropertyChanged(); } }

        private int _fastThreshold = 35;
        public int FastThreshold { get => _fastThreshold; set { _fastThreshold = Math.Clamp(value, 5, 100); OnPropertyChanged(); } }

        private bool _drawRichKeypoints = true;
        public bool DrawRichKeypoints { get => _drawRichKeypoints; set { if (_drawRichKeypoints == value) return; _drawRichKeypoints = value; OnPropertyChanged(); } }

        public List<KeypointDetectorType> DetectorSource { get; } = Enum.GetValues(typeof(KeypointDetectorType)).Cast<KeypointDetectorType>().ToList();
    }

    // 특징점 기술자 매칭: 매처 조합 열거형 (#54)
    public enum FeatureMatcherOption
    {
        SIFT_BF_L2,     // SIFT + BFMatcher (NormTypes.L2)
        SIFT_FLANN,     // SIFT + FlannBasedMatcher (KD-Tree 고속 근사 탐색)
        ORB_BF_Hamming  // ORB + BFMatcher (NormTypes.Hamming 이진 거리)
    }

    // 특징점 기술자 매칭 및 오매칭 제거 (BFMatcher / FLANN & Ratio Test) 파라미터 클래스 (#54)
    public class FeatureMatchingParams : AlgorithmParameters
    {
        private FeatureMatcherOption _matcherMode = FeatureMatcherOption.SIFT_BF_L2;
        public FeatureMatcherOption MatcherMode { get => _matcherMode; set { if (_matcherMode == value) return; _matcherMode = value; OnPropertyChanged(); } }

        private string _templateImagePath = "";
        public string TemplateImagePath { get => _templateImagePath; set { if (_templateImagePath == value) return; _templateImagePath = value; OnPropertyChanged(); } }

        // Lowe's Ratio Test 임계값 (d1 < RatioThreshold * d2)
        private double _ratioThreshold = 0.72;
        public double RatioThreshold { get => _ratioThreshold; set { _ratioThreshold = Math.Round(Math.Clamp(value, 0.40, 1.00), 2); OnPropertyChanged(); } }

        private int _maxDrawMatches = 60;
        public int MaxDrawMatches { get => _maxDrawMatches; set { _maxDrawMatches = Math.Clamp(value, 10, 200); OnPropertyChanged(); } }

        public List<FeatureMatcherOption> MatcherModeSource { get; } = Enum.GetValues(typeof(FeatureMatcherOption)).Cast<FeatureMatcherOption>().ToList();
    }

    // 호모그래피(RANSAC) 기반 기하 모델 파인더(GMF): 시각화 모드 열거형 (#55)
    public enum GmfDisplayMode
    {
        InlierMatchesAndBox,   // 좌우 비교: RANSAC Inlier 매칭선 + 타겟 4점 원근 외곽선
        SceneLocalizationOnly  // 현장 영상 단독: 4점 원근 외곽선, 중심점, 회전 각도 오버레이
    }

    // 호모그래피(RANSAC) 기반 기하 모델 파인더 (GMF) 파라미터 클래스 (#55)
    public class HomographyGmfParams : AlgorithmParameters
    {
        private GmfDisplayMode _displayMode = GmfDisplayMode.InlierMatchesAndBox;
        public GmfDisplayMode DisplayMode { get => _displayMode; set { if (_displayMode == value) return; _displayMode = value; OnPropertyChanged(); } }

        private string _templateImagePath = "";
        public string TemplateImagePath { get => _templateImagePath; set { if (_templateImagePath == value) return; _templateImagePath = value; OnPropertyChanged(); } }

        private double _ratioThreshold = 0.72;
        public double RatioThreshold { get => _ratioThreshold; set { _ratioThreshold = Math.Round(Math.Clamp(value, 0.45, 0.95), 2); OnPropertyChanged(); } }

        // RANSAC 재투영 오차 허용 임계값 (px)
        private double _ransacReprojThreshold = 5.0;
        public double RansacReprojThreshold { get => _ransacReprojThreshold; set { _ransacReprojThreshold = Math.Round(Math.Clamp(value, 1.0, 15.0), 1); OnPropertyChanged(); } }

        private int _minInliers = 10;
        public int MinInliers { get => _minInliers; set { _minInliers = Math.Clamp(value, 4, 100); OnPropertyChanged(); } }

        public List<GmfDisplayMode> DisplayModeSource { get; } = Enum.GetValues(typeof(GmfDisplayMode)).Cast<GmfDisplayMode>().ToList();
    }

    // 푸리에 변환(DFT) 및 주파수 도메인 필터링: 모드 열거형 (#56)
    public enum DftFilterMode
    {
        MagnitudeSpectrum, // FFT Shift 로그 크기 스펙트럼 시각화
        LowPassFilter,     // 저주파 통과 (블러링/평탄화)
        HighPassFilter,    // 고주파 통과 (엣지/디테일 강조)
        BandStopNotch      // 대역 저지 필터 (주기적 줄무늬·모아레 노이즈 제거)
    }

    // 푸리에 변환(DFT)과 주파수 도메인 필터링 파라미터 클래스 (#56)
    public class DftFilterParams : AlgorithmParameters
    {
        private DftFilterMode _filterMode = DftFilterMode.BandStopNotch;
        public DftFilterMode FilterMode { get => _filterMode; set { if (_filterMode == value) return; _filterMode = value; OnPropertyChanged(); } }

        private int _cutoffRadius = 45;
        public int CutoffRadius { get => _cutoffRadius; set { _cutoffRadius = Math.Clamp(value, 5, 180); OnPropertyChanged(); } }

        private int _bandWidth = 20;
        public int BandWidth { get => _bandWidth; set { _bandWidth = Math.Clamp(value, 4, 60); OnPropertyChanged(); } }

        public List<DftFilterMode> FilterModeSource { get; } = Enum.GetValues(typeof(DftFilterMode)).Cast<DftFilterMode>().ToList();
    }

    // 영상 인페인팅: 복원 알고리즘 선택 열거형 (#57)
    public enum InpaintAlgorithmOption
    {
        Telea_FastMarching, // Fast Marching Method (Alexandru Telea, 빠르고 자연스러움)
        NS_NavierStokes,    // 유체역학 Navier-Stokes 편미분방정식 기반 등조도선 전파
        ShowScratchMask     // 자동 검출된 스크래치/손상 마스크 확인
    }

    // 영상 인페인팅을 이용한 스크래치·결함 복원 (Image Inpainting) 파라미터 클래스 (#57)
    public class InpaintingParams : AlgorithmParameters
    {
        private InpaintAlgorithmOption _algorithm = InpaintAlgorithmOption.Telea_FastMarching;
        public InpaintAlgorithmOption Algorithm { get => _algorithm; set { if (_algorithm == value) return; _algorithm = value; OnPropertyChanged(); } }

        private double _inpaintRadius = 4.0;
        public double InpaintRadius { get => _inpaintRadius; set { _inpaintRadius = Math.Round(Math.Clamp(value, 1.0, 15.0), 1); OnPropertyChanged(); } }

        private int _maskThreshold = 250;
        public int MaskThreshold { get => _maskThreshold; set { _maskThreshold = Math.Clamp(value, 180, 255); OnPropertyChanged(); } }

        private int _maskDilation = 1;
        public int MaskDilation { get => _maskDilation; set { _maskDilation = Math.Clamp(value, 0, 5); OnPropertyChanged(); } }

        public List<InpaintAlgorithmOption> AlgorithmSource { get; } = Enum.GetValues(typeof(InpaintAlgorithmOption)).Cast<InpaintAlgorithmOption>().ToList();
    }

    // 비국소 평균 노이즈 제거 (Non-Local Means Denoising): 모드 열거형 (#58)
    public enum NlmModeOption
    {
        FastNlMeansColored,  // 컬러 영상 NLM (휘도 h + 색차 hColor 독립 제어)
        FastNlMeansGray,     // 그레이스케일 NLM (단일 채널 패치 유사도)
        GaussianComparison   // 일반 Gaussian Blur 비교 (엣지 뭉개짐 대조용)
    }

    // 비국소 평균 노이즈 제거 (Non-Local Means Denoising) 파라미터 클래스 (#58)
    public class NonLocalMeansParams : AlgorithmParameters
    {
        private NlmModeOption _mode = NlmModeOption.FastNlMeansColored;
        public NlmModeOption Mode { get => _mode; set { if (_mode == value) return; _mode = value; OnPropertyChanged(); } }

        // 휘도(Luminance) 노이즈 제거 강도 h
        private float _h = 10.0f;
        public float H { get => _h; set { _h = (float)Math.Round(Math.Clamp(value, 1.0f, 30.0f), 1); OnPropertyChanged(); } }

        // 색차(Color) 노이즈 제거 강도 hColor
        private float _hColor = 10.0f;
        public float HColor { get => _hColor; set { _hColor = (float)Math.Round(Math.Clamp(value, 1.0f, 30.0f), 1); OnPropertyChanged(); } }

        // 패치 비교 윈도우 크기 (홀수, 기본 7)
        private int _templateWindowSize = 7;
        public int TemplateWindowSize
        {
            get => _templateWindowSize;
            set
            {
                int v = Math.Clamp(value, 3, 11);
                if (v % 2 == 0) v++;
                _templateWindowSize = v;
                OnPropertyChanged();
            }
        }

        // 유사 패치 탐색 반경 윈도우 크기 (홀수, 기본 21)
        private int _searchWindowSize = 21;
        public int SearchWindowSize
        {
            get => _searchWindowSize;
            set
            {
                int v = Math.Clamp(value, 7, 31);
                if (v % 2 == 0) v++;
                _searchWindowSize = v;
                OnPropertyChanged();
            }
        }

        public List<NlmModeOption> ModeSource { get; } = Enum.GetValues(typeof(NlmModeOption)).Cast<NlmModeOption>().ToList();
    }

    // 1D 엣지 캘리퍼 정밀 측정 (Edge Caliper Metrology): 극성 선택 열거형 (#59)
    public enum CaliperPolarityOption
    {
        AllPairs_WidthAndPitch, // 하강-상승 엣지 쌍으로 핀 폭(Width) 및 피치(Pitch) 계측
        RisingEdgesOnly,        // Dark -> Light 상승 엣지 (+dI/dx) 단독 검출
        FallingEdgesOnly        // Light -> Dark 하강 엣지 (-dI/dx) 단독 검출
    }

    // 1D 엣지 캘리퍼와 서브픽셀 정밀 치수 측정 파라미터 클래스 (#59)
    public class EdgeCaliperParams : AlgorithmParameters
    {
        private CaliperPolarityOption _polarity = CaliperPolarityOption.AllPairs_WidthAndPitch;
        public CaliperPolarityOption Polarity { get => _polarity; set { if (_polarity == value) return; _polarity = value; OnPropertyChanged(); } }

        // 측정 캘리퍼 밴드 수직 중심 위치 (%)
        private int _roiYPercent = 38;
        public int RoiYPercent { get => _roiYPercent; set { _roiYPercent = Math.Clamp(value, 10, 85); OnPropertyChanged(); } }

        // 프로젝션 적분 밴드 높이 (px)
        private int _roiHeight = 60;
        public int RoiHeight { get => _roiHeight; set { _roiHeight = Math.Clamp(value, 10, 150); OnPropertyChanged(); } }

        // 1차 미분 엣지 판정 임계값
        private double _derivativeThreshold = 18.0;
        public double DerivativeThreshold { get => _derivativeThreshold; set { _derivativeThreshold = Math.Round(Math.Clamp(value, 5.0, 90.0), 1); OnPropertyChanged(); } }

        // 1D 프로파일 가우시안 스무딩 시그마
        private double _smoothSigma = 1.2;
        public double SmoothSigma { get => _smoothSigma; set { _smoothSigma = Math.Round(Math.Clamp(value, 0.0, 4.0), 1); OnPropertyChanged(); } }

        // 하단 1D 휘도·미분 파형 그래프 표시 여부
        private bool _showProfileGraph = true;
        public bool ShowProfileGraph { get => _showProfileGraph; set { if (_showProfileGraph == value) return; _showProfileGraph = value; OnPropertyChanged(); } }

        public List<CaliperPolarityOption> PolaritySource { get; } = Enum.GetValues(typeof(CaliperPolarityOption)).Cast<CaliperPolarityOption>().ToList();
    }

    // QR 코드 및 1D 바코드 검출·디코딩 (QR & Barcode Detection): 모드 열거형 (#60)
    public enum QrBarcodeModeOption
    {
        QrAndBarcodeCombined, // QR 코드 디코딩 + 모폴로지 1D 바코드 영역 통합 검출
        QrCodeOnly,           // OpenCV QRCodeDetector 단독 디코딩 및 정면 보정 PIP
        BarcodeRegionOnly     // Scharr 기울기 차분 + 수평 모폴로지 닫힘 기반 1D 바코드 검출
    }

    // QR 코드 및 1D 바코드 검출·디코딩 파라미터 클래스 (#60)
    public class QrBarcodeParams : AlgorithmParameters
    {
        private QrBarcodeModeOption _mode = QrBarcodeModeOption.QrAndBarcodeCombined;
        public QrBarcodeModeOption Mode { get => _mode; set { if (_mode == value) return; _mode = value; OnPropertyChanged(); } }

        // 1D 바코드 수평 막대 병합용 모폴로지 커널 폭 (홀수)
        private int _barcodeKernelWidth = 25;
        public int BarcodeKernelWidth
        {
            get => _barcodeKernelWidth;
            set { int v = Math.Clamp(value, 11, 45); if (v % 2 == 0) v++; _barcodeKernelWidth = v; OnPropertyChanged(); }
        }

        // 1D 바코드 모폴로지 커널 높이 (홀수)
        private int _barcodeKernelHeight = 7;
        public int BarcodeKernelHeight
        {
            get => _barcodeKernelHeight;
            set { int v = Math.Clamp(value, 3, 15); if (v % 2 == 0) v++; _barcodeKernelHeight = v; OnPropertyChanged(); }
        }

        // 최소 1D 바코드 후보 영역 면적 (px^2)
        private int _minBarcodeArea = 3000;
        public int MinBarcodeArea { get => _minBarcodeArea; set { _minBarcodeArea = Math.Clamp(value, 500, 30000); OnPropertyChanged(); } }

        // 정면 보정된 Straight QR 코드 썸네일 PIP 표시 여부
        private bool _showRectifiedQr = true;
        public bool ShowRectifiedQr { get => _showRectifiedQr; set { if (_showRectifiedQr == value) return; _showRectifiedQr = value; OnPropertyChanged(); } }

        public List<QrBarcodeModeOption> ModeSource { get; } = Enum.GetValues(typeof(QrBarcodeModeOption)).Cast<QrBarcodeModeOption>().ToList();
    }

    // 평균 해시 / 차분 해시 유사 이미지 검색 (Average Hash & dHash Matching): 알고리즘 열거형 (#61)
    public enum ImageHashModeOption
    {
        AverageHash_aHash,     // 평균 밝기 기준 64/256-bit 평균 해시 (aHash) + 4후보 유사도 비교
        DifferenceHash_dHash,  // 인접 픽셀 밝기 기울기 기반 차분 해시 (dHash) + 4후보 유사도 비교
        HashFingerprintView    // 쿼리 이미지의 축소 그레이스케일 + 이진 해시 비트맵 확대 시각화
    }

    // 평균 해시 매칭 (Average Hash / dHash) 파라미터 클래스 (#61)
    public class AverageHashParams : AlgorithmParameters
    {
        private ImageHashModeOption _mode = ImageHashModeOption.AverageHash_aHash;
        public ImageHashModeOption Mode { get => _mode; set { if (_mode == value) return; _mode = value; OnPropertyChanged(); } }

        // 해시 그리드 크기 (8 -> 64bit, 16 -> 256bit)
        private int _hashSize = 8;
        public int HashSize
        {
            get => _hashSize;
            set { _hashSize = value <= 12 ? 8 : 16; OnPropertyChanged(); }
        }

        // 유사 이미지 판정 최대 해밍 거리 임계값
        private int _maxHammingDistance = 12;
        public int MaxHammingDistance { get => _maxHammingDistance; set { _maxHammingDistance = Math.Clamp(value, 1, 64); OnPropertyChanged(); } }

        // 비교 후보 폴더 경로 (비어 있으면 내장 변형 후보 4종 자동 생성 비교)
        private string _compareFolder = "";
        public string CompareFolder { get => _compareFolder; set { if (_compareFolder == value) return; _compareFolder = value; OnPropertyChanged(); } }

        public List<ImageHashModeOption> ModeSource { get; } = Enum.GetValues(typeof(ImageHashModeOption)).Cast<ImageHashModeOption>().ToList();
    }

    // SimpleBlobDetector & GFTTDetector / AKAZE 특징 검출 심화: 모드 열거형 (#62)
    public enum BlobFeatureModeOption
    {
        SimpleBlob_AllFiltered, // SimpleBlobDetector (면적·원형도·볼록성·관성비 다중 임계값 필터)
        GFTTDetector_Corners,   // Feature2D 인터페이스 기반 GFTTDetector (Shi-Tomasi)
        AKAZE_SurfAlternative   // 특허 무료 SURF 고속 대안 AKAZE 비선형 스케일 공간 검출기
    }

    // SimpleBlobDetector & GFTT / AKAZE 파라미터 클래스 (#62)
    public class SimpleBlobFeatureParams : AlgorithmParameters
    {
        private BlobFeatureModeOption _mode = BlobFeatureModeOption.SimpleBlob_AllFiltered;
        public BlobFeatureModeOption Mode { get => _mode; set { if (_mode == value) return; _mode = value; OnPropertyChanged(); } }

        private float _minArea = 150.0f;
        public float MinArea { get => _minArea; set { _minArea = Math.Clamp(value, 20.0f, 5000.0f); OnPropertyChanged(); } }

        private float _minCircularity = 0.75f;
        public float MinCircularity { get => _minCircularity; set { _minCircularity = (float)Math.Round(Math.Clamp(value, 0.0f, 0.99f), 2); OnPropertyChanged(); } }

        private float _minConvexity = 0.85f;
        public float MinConvexity { get => _minConvexity; set { _minConvexity = (float)Math.Round(Math.Clamp(value, 0.0f, 0.99f), 2); OnPropertyChanged(); } }

        private float _minInertiaRatio = 0.60f;
        public float MinInertiaRatio { get => _minInertiaRatio; set { _minInertiaRatio = (float)Math.Round(Math.Clamp(value, 0.0f, 0.99f), 2); OnPropertyChanged(); } }

        private int _maxCorners = 120;
        public int MaxCorners { get => _maxCorners; set { _maxCorners = Math.Clamp(value, 20, 500); OnPropertyChanged(); } }

        public List<BlobFeatureModeOption> ModeSource { get; } = Enum.GetValues(typeof(BlobFeatureModeOption)).Cast<BlobFeatureModeOption>().ToList();
    }

    // 파노라마 사진 생성기 (Panorama Image Stitching): 모드 열거형 (#63)
    public enum PanoramaModeOption
    {
        HomographyFeatherBlend, // SIFT + RANSAC Homography + 선형 알파 페더 블렌딩
        OpenCvStitcherApi,      // OpenCV 고수준 Stitcher.Create(Panorama) 자동 합성
        ShowFeatureMatches      // 좌·우 이미지 간 SIFT RANSAC Inlier 매칭선 시각화
    }

    // 파노라마 사진 생성기 파라미터 클래스 (#63)
    public class PanoramaStitchingParams : AlgorithmParameters
    {
        private PanoramaModeOption _mode = PanoramaModeOption.HomographyFeatherBlend;
        public PanoramaModeOption Mode { get => _mode; set { if (_mode == value) return; _mode = value; OnPropertyChanged(); } }

        private string _rightImagePath = "";
        public string RightImagePath { get => _rightImagePath; set { if (_rightImagePath == value) return; _rightImagePath = value; OnPropertyChanged(); } }

        private double _ratioThreshold = 0.75;
        public double RatioThreshold { get => _ratioThreshold; set { _ratioThreshold = Math.Round(Math.Clamp(value, 0.50, 0.90), 2); OnPropertyChanged(); } }

        private int _featherBlendWidth = 50;
        public int FeatherBlendWidth { get => _featherBlendWidth; set { _featherBlendWidth = Math.Clamp(value, 0, 120); OnPropertyChanged(); } }

        public List<PanoramaModeOption> ModeSource { get; } = Enum.GetValues(typeof(PanoramaModeOption)).Cast<PanoramaModeOption>().ToList();
    }

    // 동영상 배경 제거 (Background Subtraction: MOG2 & KNN): 모드 열거형 (#64)
    public enum BgSubModeOption
    {
        MOG2_ForegroundAndBox, // 가우시안 혼합 모델(MOG2) 전경 분리 + 이동 객체 검출
        KNN_ForegroundAndBox,  // K-최근접 이웃(KNN) 배경 모델 전경 분리 + 이동 객체 검출
        ForegroundMaskOnly     // 3치 전경 마스크 시각화 (배경=0, 그림자=127, 전경=255)
    }

    // 동영상 배경 제거 (MOG2 / KNN) 파라미터 클래스 (#64)
    public class BgSubtractionParams : AlgorithmParameters
    {
        private BgSubModeOption _mode = BgSubModeOption.MOG2_ForegroundAndBox;
        public BgSubModeOption Mode { get => _mode; set { if (_mode == value) return; _mode = value; OnPropertyChanged(); } }

        private int _history = 30;
        public int History { get => _history; set { _history = Math.Clamp(value, 10, 200); OnPropertyChanged(); } }

        private double _varThreshold = 25.0;
        public double VarThreshold { get => _varThreshold; set { _varThreshold = Math.Round(Math.Clamp(value, 8.0, 80.0), 1); OnPropertyChanged(); } }

        private bool _detectShadows = true;
        public bool DetectShadows { get => _detectShadows; set { if (_detectShadows == value) return; _detectShadows = value; OnPropertyChanged(); } }

        private int _minObjectArea = 400;
        public int MinObjectArea { get => _minObjectArea; set { _minObjectArea = Math.Clamp(value, 100, 5000); OnPropertyChanged(); } }

        public List<BgSubModeOption> ModeSource { get; } = Enum.GetValues(typeof(BgSubModeOption)).Cast<BgSubModeOption>().ToList();
    }

    // 옵티컬 플로우 (Optical Flow: Lucas-Kanade & Farneback): 모드 열거형 (#65)
    public enum OpticalFlowModeOption
    {
        LucasKanade_SparseTracks, // 희소 피라미드 Lucas-Kanade 특징점 궤적 추적
        Farneback_DenseHsvFlow,   // 밀집 Farneback 이동 방향(Hue)·속도(Value) 컬러맵
        Farneback_VectorField     // 밀집 Farneback 격자 화살표 벡터장 오버레이
    }

    // 옵티컬 플로우 파라미터 클래스 (#65)
    public class OpticalFlowParams : AlgorithmParameters
    {
        private OpticalFlowModeOption _mode = OpticalFlowModeOption.LucasKanade_SparseTracks;
        public OpticalFlowModeOption Mode { get => _mode; set { if (_mode == value) return; _mode = value; OnPropertyChanged(); } }

        private int _winSize = 15;
        public int WinSize { get => _winSize; set { int v = Math.Clamp(value, 9, 31); if (v % 2 == 0) v++; _winSize = v; OnPropertyChanged(); } }

        private int _maxCorners = 80;
        public int MaxCorners { get => _maxCorners; set { _maxCorners = Math.Clamp(value, 20, 200); OnPropertyChanged(); } }

        private int _flowGridStep = 18;
        public int FlowGridStep { get => _flowGridStep; set { _flowGridStep = Math.Clamp(value, 10, 32); OnPropertyChanged(); } }

        public List<OpticalFlowModeOption> ModeSource { get; } = Enum.GetValues(typeof(OpticalFlowModeOption)).Cast<OpticalFlowModeOption>().ToList();
    }

    // MeanShift & CamShift 객체 추적: 모드 열거형 (#66)
    public enum MeanCamShiftModeOption
    {
        MeanShift_FixedWindow,    // 고정 크기 창 MeanShift 추적 (크기·회전 변화 시 한계 비교)
        CamShift_AdaptiveRotated, // 크기·회전 자동 적응 CamShift 추적 (RotatedRect)
        BackProjectionProbMap     // HSV Hue 히스토그램 역투영(CalcBackProject) 확률 맵 시각화
    }

    // MeanShift & CamShift 객체 추적 파라미터 클래스 (#66)
    public class MeanCamShiftParams : AlgorithmParameters
    {
        private MeanCamShiftModeOption _mode = MeanCamShiftModeOption.CamShift_AdaptiveRotated;
        public MeanCamShiftModeOption Mode { get => _mode; set { if (_mode == value) return; _mode = value; OnPropertyChanged(); } }

        private int _hueBins = 32;
        public int HueBins { get => _hueBins; set { _hueBins = Math.Clamp(value, 16, 180); OnPropertyChanged(); } }

        private int _minSaturation = 60;
        public int MinSaturation { get => _minSaturation; set { _minSaturation = Math.Clamp(value, 20, 180); OnPropertyChanged(); } }

        private int _maxIterations = 10;
        public int MaxIterations { get => _maxIterations; set { _maxIterations = Math.Clamp(value, 5, 30); OnPropertyChanged(); } }

        public List<MeanCamShiftModeOption> ModeSource { get; } = Enum.GetValues(typeof(MeanCamShiftModeOption)).Cast<MeanCamShiftModeOption>().ToList();
    }

    // OpenCV Tracking API (CSRT / KCF / MIL): 트래커 선택 열거형 (#67)
    public enum TrackerApiModeOption
    {
        Tracker_CSRT, // CSRT (Channel & Spatial Reliability): 최고 정확도, 크기 변화·가려짐 강인
        Tracker_KCF,  // KCF (Kernelized Correlation Filters): 초고속 실시간 추적
        Tracker_MIL   // MIL (Multiple Instance Learning): OpenCV Core 기본 탑재 트래커
    }

    // OpenCV Tracking API 파라미터 클래스 (#67)
    public class ObjectTrackerApiParams : AlgorithmParameters
    {
        private TrackerApiModeOption _trackerType = TrackerApiModeOption.Tracker_CSRT;
        public TrackerApiModeOption TrackerType { get => _trackerType; set { if (_trackerType == value) return; _trackerType = value; OnPropertyChanged(); } }

        private int _totalFrames = 24;
        public int TotalFrames { get => _totalFrames; set { _totalFrames = Math.Clamp(value, 10, 40); OnPropertyChanged(); } }

        private bool _simulatePartialOcclusion = true;
        public bool SimulatePartialOcclusion { get => _simulatePartialOcclusion; set { if (_simulatePartialOcclusion == value) return; _simulatePartialOcclusion = value; OnPropertyChanged(); } }

        public List<TrackerApiModeOption> TrackerTypeSource { get; } = Enum.GetValues(typeof(TrackerApiModeOption)).Cast<TrackerApiModeOption>().ToList();
    }

    // 칼만 필터 이동 궤적 예측 및 보정 (Kalman Filter Trajectory Prediction): 모드 열거형 (#68)
    public enum KalmanModeOption
    {
        NoisyMeasurementSmoothing, // 센서 관측 노이즈 실시간 평활화 및 RMSE 감소 비교
        FullOcclusionPrediction,   // 중앙 10프레임 완전 가려짐(Occlusion) 구간 순수 Predict() 예측
        StrongSmoothingLowQ        // 낮은 Q / 높은 R 설정으로 초안정 관성 궤적 추정
    }

    // 칼만 필터 파라미터 클래스 (#68)
    public class KalmanFilterParams : AlgorithmParameters
    {
        private KalmanModeOption _mode = KalmanModeOption.FullOcclusionPrediction;
        public KalmanModeOption Mode { get => _mode; set { if (_mode == value) return; _mode = value; OnPropertyChanged(); } }

        private double _processNoiseQ = 0.03;
        public double ProcessNoiseQ { get => _processNoiseQ; set { _processNoiseQ = Math.Round(Math.Clamp(value, 0.001, 1.0), 3); OnPropertyChanged(); } }

        private double _measurementNoiseR = 15.0;
        public double MeasurementNoiseR { get => _measurementNoiseR; set { _measurementNoiseR = Math.Round(Math.Clamp(value, 0.5, 50.0), 1); OnPropertyChanged(); } }

        private double _sensorNoiseSigma = 14.0;
        public double SensorNoiseSigma { get => _sensorNoiseSigma; set { _sensorNoiseSigma = Math.Round(Math.Clamp(value, 2.0, 30.0), 1); OnPropertyChanged(); } }

        public List<KalmanModeOption> ModeSource { get; } = Enum.GetValues(typeof(KalmanModeOption)).Cast<KalmanModeOption>().ToList();
    }

}
