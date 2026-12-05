# 📄 WPF OpenCV 라이브러리를 이용한 비전프로그램 개발
---


## 📅 2026년 12월 05일 (Twenty-Second Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #68 (Part G 최종편) 적용.
- `KalmanFilter(4, 2)` 등속도 모델(`[x, y, vx, vy]`) 기반 이동 궤적 예측·보정 구현.
- 센서 관측 노이즈 평활화, 중앙 10프레임 완전 가려짐(Occlusion) 구간 순수 `Predict()` 예측 및 RMSE 오차 감소율 계측 기능 추가.

---


## 📅 2026년 12월 05일 (Twenty-First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #67 적용.
- Part G 네 번째 단계로 OpenCV Tracking API (`TrackerCSRT`, `TrackerKCF`, `TrackerMIL`) 객체 추적 비교 구현.
- 부분 가려짐(Occlusion) 기둥 통과 시뮬레이션 및 Ground Truth 대비 FPS·평균 중심 오차(px)·IoU 정량 계측 기능 추가.

---


## 📅 2026년 12월 05일 (Twentieth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #66 적용.
- Part G 세 번째 단계로 HSV 히스토그램 역투영(`Cv2.CalcBackProject`) 기반 MeanShift(고정 크기 창) 및 CamShift(크기·회전 자동 적응 `RotatedRect`) 객체 추적 비교 구현.

---


## 📅 2026년 12월 05일 (Nineteenth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #65 적용.
- Part G 두 번째 단계로 옵티컬 플로우(Optical Flow: Lucas-Kanade & Farneback) 구현.
- `Cv2.CalcOpticalFlowPyrLK()` 희소 특징점 16프레임 궤적 추적 및 `Cv2.CalcOpticalFlowFarneback()` 밀집 HSV 방향·속도 컬러맵 / 격자 화살표 벡터장 시각화 추가.

---


## 📅 2026년 12월 05일 (Eighteenth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #64 적용.
- Part G(동영상 모션 분석 및 객체 추적) 첫 번째 단계로 동영상 배경 제거(Background Subtraction: MOG2 & KNN) 구현.
- `BackgroundSubtractorMOG2`, `BackgroundSubtractorKNN` 30프레임 연속 배경 학습, 그림자(127) vs 전경(255) 분리 및 이동 객체 바운딩 박스·마스크 PIP 오버레이 기능 추가.

---


## 📅 2026년 12월 05일 (Seventeenth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #63 적용.
- Part F 세 번째(실전 Example) 단계로 파노라마 사진 생성기(Panorama Image Stitching) 구현.
- SIFT + BFMatcher Ratio Test + `Cv2.FindHomography(Ransac)` + `Cv2.WarpPerspective` 선형 페더 블렌딩(Feather Blending) 및 `Stitcher.Create(Panorama)` API 비교 기능 추가.

---


## 📅 2026년 12월 05일 (Sixteenth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #62 적용.
- Part F 두 번째 단계로 `SimpleBlobDetector` 다중 임계값 블롭 검출(면적·원형도·볼록성·관성비 필터) 및 `Feature2D` 인터페이스 기반 `GFTTDetector`, 특허 무료 SURF 대안 `AKAZE` 검출 비교 구현.

---


## 📅 2026년 12월 05일 (Fifteenth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #61 적용.
- Part F 첫 번째 단계로 평균 해시(Average Hash) 및 차분 해시(dHash) 기반 유사 이미지 검색 구현.
- 64-bit / 256-bit 이미지 지문(Fingerprint) 생성, 해밍 거리(Hamming Distance) 유사도 판정 및 2×2 후보 비교 대시보드·지문 비트맵 시각화 기능 추가.

---


## 📅 2026년 12월 05일 (Fourteenth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #60 (Part E 최종편) 적용.
- QR 코드 및 1D 바코드 검출·디코딩(QR & Barcode Detection) 구현.
- `QRCodeDetector.DetectAndDecode()` 기반 QR 다각형·URL 디코딩·정면 보정(Straight QR) PIP 오버레이 및 Scharr 기울기 차분(`|Gx|-|Gy|`) + 수평 모폴로지 닫힘 기반 1D 바코드 영역 검출 기능 추가.

---


## 📅 2026년 12월 05일 (Thirteenth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #59 적용.
- Part E 네 번째 단계로 1D 엣지 캘리퍼와 서브픽셀 정밀 치수 측정(1D Edge Caliper Metrology) 구현.
- `Cv2.Reduce()` 1D 프로젝션 프로파일, 1차 미분 극값 탐색, 3점 포물선 서브픽셀 보간(`0.01 px`) 및 핀 폭(Width)·피치(Pitch)·오실로스코프 파형 오버레이 기능 추가.

---


## 📅 2026년 12월 05일 (Twelfth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #58 적용.
- Part E 세 번째 단계로 비국소 평균 노이즈 제거(Non-Local Means Denoising) 구현.
- `Cv2.FastNlMeansDenoisingColored()`, `Cv2.FastNlMeansDenoising()`과 일반 `Cv2.GaussianBlur()` 비교 기능 및 PSNR/처리시간 계측 추가.

---


## 📅 2026년 12월 05일 (Eleventh Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #57 적용.
- Part E 두 번째 단계로 영상 인페인팅을 이용한 스크래치·결함 복원(Image Inpainting: Telea & NS) 구현.
- 손상 마스크 자동 추출 및 `Cv2.Inpaint()`(`InpaintTypes.Telea`, `InpaintTypes.NS`) 복원 비교 기능 추가.

---


## 📅 2026년 12월 05일 (Tenth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #56 적용.
- Part E(주파수 도메인, 복원 및 정밀 측정) 첫 번째 단계로 푸리에 변환(DFT)과 주파수 도메인 필터링 구현.
- `Cv2.Dft()`, `Cv2.Idft()`, `Cv2.Magnitude()` 기반 FFT Shift 스펙트럼 시각화 및 Low-Pass / High-Pass / Band-Stop 주기적 패턴 노이즈 제거 기능 추가.

---


## 📅 2026년 12월 05일 (Ninth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #55 적용.
- Part D 다섯 번째(최종) 단계로 호모그래피(RANSAC) 기반 기하 모델 파인더(GMF: Geometric Model Finder) 구현.
- `Cv2.FindHomography(..., HomographyMethods.Ransac)`로 오매칭을 완전 배제한 Inlier 매칭선과 `Cv2.PerspectiveTransform()` 기반 4점 원근 외곽선·중심점·회전 각도 산출 기능 추가.

---


## 📅 2026년 12월 05일 (Eighth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #54 적용.
- Part D 네 번째 단계로 특징점 기술자 매칭 및 오매칭 제거(BFMatcher / FLANN & Lowe's Ratio Test) 구현.
- SIFT(`L2` / `FlannBasedMatcher`)와 ORB(`Hamming`)의 `KnnMatch(k=2)` 및 Lowe's Ratio Test(`d1 < r × d2`) 오매칭 제거 시각화 추가.

---


## 📅 2026년 12월 05일 (Seventh Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #53 적용.
- Part D 세 번째 단계로 스케일·회전 불변 특징점 검출(SIFT / ORB / FAST) 구현.
- `SIFT.Create()`, `ORB.Create()`, `FastFeatureDetector.Create()` 성능 비교 및 `Cv2.DrawKeypoints()`(`DrawRichKeypoints`) 스케일 반경·방향 각도 시각화 추가.

---


## 📅 2026년 12월 05일 (Sixth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #52 적용.
- Part D 두 번째 단계로 해리스 코너 및 서브픽셀 코너 검출(Harris, Shi-Tomasi & Sub-pixel Corners) 구현.
- `Cv2.CornerHarris()`, `Cv2.GoodFeaturesToTrack()`, `Cv2.CornerSubPix()` 비교 및 소수점 단위 초정밀 코너 좌표·평균 보정 이동량 시각화 추가.

---


## 📅 2026년 12월 05일 (Fifth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #51 적용.
- Part D(템플릿 매칭 및 코너·특징점·GMF) 첫 번째 단계로 템플릿 매칭과 다중 객체 검출(Template Matching & NMS) 구현.
- `Cv2.MatchTemplate()`(`CCoeffNormed`, `CCorrNormed`, `SqDiffNormed`) 응답 히트맵 시각화 및 IoU 기반 비최대 억제(NMS) 다중 부품 검출 기능 추가.

---


## 📅 2026년 12월 05일 (Fourth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #50 적용.
- Part C(외곽선 기하학 및 형상 분석) 네 번째(최종) 단계로 휴 모멘트 기반 형상 매칭(Hu Moments & Shape Matching) 구현.
- `Moments.HuMoments()`와 `Cv2.MatchShapes()`(`ShapeMatchModes.I1`, `I2`, `I3`)를 이용해 크기·회전·위치 변화에 불변하는 양품(OK)/불량(NG) 형상 매칭 판정 시각화 추가.

---


## 📅 2026년 12월 05일 (Third Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #49 적용.
- Part C(외곽선 기하학 및 형상 분석) 세 번째 단계로 다각형 근사화 및 볼록 껍질·오목 결함(Polygon Approx & Convexity Defects) 구현.
- `Cv2.ApproxPolyDP()` 기반 삼각형·사각형·오각형·육각형·원 자동 분류 및 `Cv2.ConvexHull()`, `Cv2.ConvexityDefects()` 기반 오목 깊이(px) 검출·파손 결함 시각화 추가.

---


## 📅 2026년 12월 05일 (Second Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #48 적용.
- Part C(외곽선 기하학 및 형상 분석) 두 번째 단계로 최소 외접 도형 및 타원·직선 피팅(Bounding Shapes & Curve Fitting) 구현.
- `Cv2.MinAreaRect()` vs `Cv2.BoundingRect()` 비교, `Cv2.MinEnclosingCircle()`·`Cv2.MinEnclosingTriangle()` 외접 도형 산출, `Cv2.FitEllipse()`·`Cv2.FitLine()` 최소자승 피팅 시각화 추가.

---


## 📅 2026년 12월 05일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #47 적용.
- Part C(외곽선 기하학 및 형상 분석) 첫 번째 단계로 이미지 모멘트와 주축 방향 각도 분석(Image Moments & Orientation) 구현.
- `Cv2.Moments()`의 0차/1차 공간 모멘트(`M00, M10, M01`)로 무게중심(Centroid)을 산출하고, 2차 중심 모멘트(`Mu20, Mu02, Mu11`)로 주축 회전 각도($\theta$)와 이심률(Eccentricity)을 계산해 주축/단축 화살표로 시각화.

---


## 📅 2026년 11월 24일 (Fourth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #46 적용.
- 연속 영역 변환 및 분할 심화 시리즈 여섯 번째(최종) 단계로 평균 이동 필터(Mean Shift Filtering & Segmentation) 구현.
- `Cv2.PyrMeanShiftFiltering()`을 이용해 공간 반경(`sp`), 색상 반경(`sr`), 피라미드 최대 레벨(`maxLevel`)에 따른 경계 보존 평탄화·포스터화 및 분할 경계선 오버레이 기능 추가.

---


## 📅 2026년 11월 24일 (Third Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #45 적용.
- 연속 영역 변환 및 분할 심화 시리즈 다섯 번째 단계로 그랩컷 심화(Interactive GrabCut with Mask Refinement) 구현.
- 1차 사각형 ROI 초기화(`GrabCutModes.InitWithRect`) 후 4클래스 마스크(`BGD`, `PR_BGD`, `PR_FGD`, `FGD`) 시각화 및 사용자 확실한 전경(`GC_FGD=1`)·배경(`GC_BGD=0`) 시드 주입을 통한 2차 정밀 보정(`GrabCutModes.InitWithMask`) 파이프라인 추가.

---


## 📅 2026년 11월 24일 (Second Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #44 적용.
- 연속 영역 변환 및 분할 심화 시리즈 네 번째 단계로 워터셰드 심화(Gradient Watershed & Touching Objects) 구현.
- 모폴로지 그라디언트(`MorphTypes.Gradient`) 지형도와 `Cv2.DistanceTransform()` 기반 마커 제어를 결합해 서로 맞닿은 객체(Touching Coins)의 과분할을 억제하고 개별 분리·카운팅하는 파이프라인 추가.
- 단계별 시각화 모드(`MorphGradientMap`, `MarkerSeeds`, `WatershedCounted`) 및 번호 오버레이 구현.

---


## 📅 2026년 11월 24일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #43 적용.
- 연속 영역 변환 및 분할 심화 시리즈 세 번째 단계로 색 채우기(Flood Fill Segmentation) 구현.
- `Cv2.FloodFill()`을 이용해 시드 포인트(Seed Point) 기반 영역 확장, 고정 범위(`FloodFillFlags.FixedRange`) vs 부동 범위(Floating Range) 비교 구현.
- `(rows+2, cols+2)` 패딩 마스크와 `FloodFillFlags.MaskOnly` 플래그를 활용한 분할 마스크 단독 추출 기능 추가.

---


## 📅 2026년 11월 23일 (Second Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #42 적용.
- 연속 영역 변환 및 분할 심화 시리즈 두 번째 단계로 연결 요소 레이블링 심화(CCL Algorithms & Shape Descriptors) 구현.
- `Cv2.ConnectedComponentsWithStatsWithAlgorithm()`을 통해 BBDT(Grana), Spaghetti(Bolelli), SAUF(Wu) 고속 CCL 알고리즘 선택 및 실행 시간 측정 기능 추가.
- 단순 면적 필터링을 넘어 종횡비(Aspect Ratio), 면적 충실도(Extent), 원형도(Circularity) 형상 특징량 기반 블롭 선별 및 오버레이 시각화 구현.

---


## 📅 2026년 11월 23일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #41 적용. 
- 연속 영역 변환 및 분할 심화 시리즈 첫 번째 단계로 거리 변환 심화(Distance Transform Deep-Dive) 구현. 
- `Cv2.DistanceTransform()`을 이용해 L1(맨해튼), L2(유클리드), C(체비쇼프) 거리 메트릭 및 마스크 크기(`Mask3`, `Mask5`, `Precise`)에 따른 등고선 형태 비교 구현.
- `Cv2.DistanceTransformWithLabels()` 기반 보로노이 다이어그램(Voronoi Diagram) 영역 분할 및 거리 능선 기반 중심 골격화(Medial Skeleton) 모드 추가.

---


## 📅 2026년 11월 17일 (Second Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #40 적용. 
- 허프 변환(Hough Transform) 시리즈 세 번째 단계로 허프 원 변환(Hough Circle Transform) 구현. 
- OpenCvSharp의 `Cv2.HoughCircles()` 함수를 활용해 `HoughModes.Gradient` 및 `HoughModes.GradientAlt` 2단계 원 검출과 중심점·반지름 텍스트 오버레이 구현.
- `HoughCircleParams`를 통해 누적기 해상도 반비례율(`Dp`), 최소 중심 거리(`MinDist`), Canny 상한(`Param1`), 중심 임계값/원형도(`Param2`, `GradientAltPerfectness`), 반지름 범위(`MinRadius`, `MaxRadius`) 조절 기능 추가.

---


## 📅 2026년 11월 17일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #39 적용. 
- 허프 변환(Hough Transform) 시리즈 두 번째 단계로 확률적 허프 선 변환(Probabilistic Hough Line Transform) 구현. 
- OpenCvSharp의 `Cv2.HoughLinesP()` 함수를 활용해 Canny 엣지 픽셀을 무작위 샘플링하고, 시작점(`P1`)과 끝점(`P2`) 좌표를 가진 유한 선분(`LineSegmentPoint`) 검출 구현.
- `HoughLinesPParams`를 통해 최소 선분 길이(`MinLineLength`), 최대 끊김 허용 간격(`MaxLineGap`), 끝점 마커 표시(`DrawEndpoints`), Canny 배경 표시(`ShowCannyEdges`) 조절 기능 추가.

---


## 📅 2026년 11월 16일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #38 적용. 
- 허프 변환(Hough Transform) 시리즈 첫 번째 단계로 표준 허프 선 변환(Standard Hough Line Transform) 구현. 
- OpenCvSharp의 `Cv2.HoughLines()` 함수를 활용해 Canny 엣지 픽셀을 극좌표 `(ρ, θ)` 누적 배열에 투표하여 직선을 검출하고 직교좌표 무한 직선으로 오버레이 렌더링.
- `HoughLineParams`를 통해 Canny 임계값(`CannyThreshold1`, `CannyThreshold2`), 거리/각도 해상도(`Rho`, `ThetaDegrees`), 누적 투표 임계값(`Threshold`), 다중 스케일 제수(`Srn`, `Stn`), 각도 범위 필터(`MinThetaDegrees`, `MaxThetaDegrees`), Canny 배경 표시(`ShowCannyEdges`) 조절 기능 추가.

---


## 📅 2026년 11월 15일 (Fourth Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #37 적용. 
- Image Segmentation (영상 분할) 네 번째 단계로 GrabCut & K-Means Segmentation (색상 군집화 및 그래프 컷 기반 전경 추출) 구현. 
- OpenCvSharp의 `Cv2.Kmeans()` 함수를 활용한 K-평균 색상 클러스터링 분할 및 `Cv2.GrabCut()` 함수를 활용한 사각형 ROI 기반 전경(Foreground) 분리 추출 구현.
- `ColorSegmentationMethod` (`KMeansClustering`, `GrabCutRect`) 전환 시 WPF `DataTrigger`를 통해 각 알고리즘 전용 파라미터 UI가 동적으로 표시되도록 구성.

---


## 📅 2026년 11월 15일 (Third Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #36 적용. 
- Image Segmentation (영상 분할) 세 번째 단계로 Watershed Segmentation (거리 변환 및 마커 기반 분수령 알고리즘) 구현. 
- OpenCvSharp의 `Cv2.DistanceTransform()` 및 `Cv2.Watershed()` 함수를 결합하여 서로 맞닿거나 인접한 객체들을 지형학적 분수령 원리로 분리.
- 단계별 시각화 모드(`WatershedDisplayMode`: `DistanceTransform`, `SureForegroundMarkers`, `WatershedResult`) 및 거리 임계 비율(`DistanceThresholdRatio`), 모폴로지 커널 크기(`MorphKernelSize`) 조절 기능 추가.

---


## 📅 2026년 11월 15일 (Second Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #35 적용. 
- Image Segmentation (영상 분할) 두 번째 단계로 Connected Components / Blob Labeling (연결 성분 레이블링 및 블롭 분석) 구현. 
- OpenCvSharp의 `Cv2.ConnectedComponentsWithStats()` 함수를 사용하여 라벨 맵(Labels), 객체별 통계(Stats: Left, Top, Width, Height, Area), 무게중심(Centroids) 동시 추출.
- PixelConnectivity (Connectivity4, Connectivity8) 선택 기능 및 최소 블롭 면적 필터(MinArea) 추가.
- 라벨별 고유 색상 분할 시각화(Colorize Blobs) 및 바운딩 박스, 무게중심(Centroid) 마커, 객체 번호/면적 텍스트 오버레이 표시 기능 구현.

---


## 📅 2026년 11월 15일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #34 적용. 
- Image Segmentation (영상 분할) 첫 번째 단계로 Contour Detection (외곽선 검출 및 영역 분할) 구현. 
- OpenCvSharp의 `Cv2.FindContours()`, `Cv2.DrawContours()`, `Cv2.ContourArea()`, `Cv2.BoundingRect()` 함수 사용.
- RetrievalModes (External, List, CComp, Tree) 및 ContourApproximationModes (ApproxNone, ApproxSimple 등) 선택 기능 추가.
- 전처리 이진화 임계값(Threshold), 반전(InvertBinary), 최소 면적 필터(MinArea), 바운딩 박스 및 객체 번호/면적 표시 기능 구현.

---


## 📅 2026년 01월 21일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #33 적용. 
- Image Pyramid 연산 구현. 
- Gaussian Pyramid, Laplacian Pyramid 처리 가능하도록 추가. 
- PyramidUp, PyramidDown 함수 사용.
- Laplacian Pyramid 의 경우, 원본 이미지에서 cv2.pyUp() 함수를 통해 확대한 영상을 빼면 원본과 확대한 영상의 차이가 되며, 확대 영상에 더하면 원본 복원이 가능.
- UI의 상태바에 이미지 로딩 시 파일명과 해상도를 표시 하도록 수정하였으며, 이미지 처리 후에도 동일하게 표시되도록 수정.
- 체크 박스에 의해 원본 영상으로 돌아 갈때에도 상태바에 파일명과 해상도가 표시되도록 수정.

---


## 📅 2026년 01월 15일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #32 적용. 
- 영상 필터의 Morphology 연산 구현. 
- Morphology 에서 Erosion, dilation, Opening, Closing, Gradient, Top-Hat, Black-Hat 처리 가능하도록 추가.


---


## 📅 2026년 01월 09일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #31 적용. 
- 영상 필터의 Edged Detection Filter 에 7가지 항목에 대해 구현. 
- BasicDifferential, Roberts, Prewitt, Sobel, Scharr, Laplacian, Canny Edge 


---


## 📅 2026년 01월 07일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #30 적용. 
- 영상 필터링 에서 Average Blur, Box Filter, Gaussian Blur, Median Blur, Bilateral Filter 에 대해 OpenCV 함수 사용하여 구현.
- AutoFilterParameters 클래스 추가하여 필터 파라미터 관리.

---


## 📅 2026년 01월 06일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #29 적용. 
- 영상 필터링 에서 Convolution 과 kernel 행렬을 이용한 필터링 알고리즘(Blur, Sharpen, Edge) 추가.

---



## 📅 2026년 01월 02일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #28 적용. 
- Camera Calibration 알고리즘 추가. (Chessboard 패턴 인식 및 카메라 보정 구현)

---




## 📅 2025년 12월 29일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #27 적용. 
- Lens Distortion 알고리즘 추가. (볼록왜곡, 오목왜곡 구현)
- Manual Calculation 방식 으로 구현.
- Dubug 모드에서 조건부 컴파일 조건 설정: ManualCalculate 설정.

---


## 📅 2025년 12월 28일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #26 적용. 
- Lens Distortion 알고리즘 추가. (볼록왜곡, 오목왜곡 구현)
- OpenCV Polar 함수를 사용하여 구현.

---


## 📅 2025년 12월 27일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #25 적용. 
- Lens Distortion 알고리즘 추가. (Remap 함수 사용)

---


## 📅 2025년 12월 26일 (Second Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #24 적용. 
- Perspective Transform 알고리즘 추가. (getPerspectiveTransform 사용)
- 4점 지정하여 원근 변환 구현 (warpPerspective 구현)

---



## 📅 2025년 12월 26일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #23 적용. 
- Affine Transform 알고리즘 추가 (getAffineTransform 사용)
- 3점 지정하여 기하학적 변환 구현 (warpAffine 구현)

---

## 📅 2025년 12월 24일 (Second Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #22 적용. 
- Geometric Transform 알고리즘 추가 (warpAffine 구현)

---


## 📅 2025년 12월 24일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #21 적용. 
- Histogram 알고리즘 선택 후 실행 시 발생하는 버그 수정.
(이미지 로딩 후 히스토그램 선택하여 실행할때, ImgView 영역에 히스토그램 그래프가 그려지던 버그 수정)

---


## 📅 2025년 12월 22일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #17 ~ #20 적용. 
- Normalize 알고리즘 추가 (Normalize 윈도우 생성하여 그래프를 출력하도록 구현).
- Equalize 알고리즘 추가 (Equalize 윈도우 생성하여 그래프를 출력하도록 구현).
- CLAHE 알고리즘 추가 (CLAHE 윈도우 생성하여 그래프를 출력하도록 구현).

---

## 📅 2025년 12월 18일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #17 적용. 
- Histogram 알고리즘 추가 (Histogram 윈도우 생성하여 그래프를 출력하도록 구현).
- HistogramWindow.xaml 파일 추가.

---

## 📅 2025년 12월 17일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #14, #15, #16 적용. 
- Otsu 이진화 메뉴 추가.
- Adaptive Threshold 이진화 메뉴 추가.

---

## 📅 2025년 12월 10일 (First Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #13 적용. 
- Line, Circle, Rectangle 그리기 메뉴 추가.
- Line 을 그린 다음 끝점에 직선의 거리를 픽셀 값으로 표기하도록 코드 추가.

- WPF 기반의 OpenCV 영상처리 프로젝트 #13-1 적용. 
- 이미지 위에 ROI 사각형이 그려지고, 확대/축소하였을 때 ROI 사각형의 비율이 안맞는 문제 수정.

---

## 📅 2025년 12월 09일 (Second Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #12 적용.

---

## 📅 2025년 12월 09일 (Frist Commit)
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #11 적용.

---

## 📅 2025년 12월 05일
**작성자:** indy  
**검토자:** indy

### 1. 개요
- Blog 게시물 작성 코드: WPF와 OpenCV를 활용한 비전 프로그램 개발 방법 소개

### 2. 진행 내용
- WPF 기반의 OpenCV 영상처리 프로젝트 #9, #10 코드 적용.

---



