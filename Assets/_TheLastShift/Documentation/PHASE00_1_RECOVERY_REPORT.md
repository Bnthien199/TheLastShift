# Phase 00.1 · Khôi phục độ ổn định và hiệu năng

**FAIL.** EditMode đạt 328/360, còn 32 lỗi ở lượt EditScoped.xml. Đã khôi phục 15 trong 47 bài ban đầu. So sánh theo tên bài (có ánh xạ phép kiểm tra Subject 017) không phát hiện lỗi mới.

## Thay đổi và checkpoint

Trong Assets/_TheLastShift, Prefabs/Enemies/TheWatcher.prefab và Prefabs/Characters/Subject017_Floor3_QA.prefab lưu agent ở trạng thái tắt. Component mới Scripts/Navigation/SceneNavMeshAgentStartup.cs trên prefab Watcher bật agent trong Start sau khi tìm thấy mặt NavMesh đúng loại trong bán kính 0,32 m. Subject 017 dùng quy trình hiện có của motor, kiểm tra mặt sàn tầng ba trước khi bật agent tại điểm sinh. Hai prefab trước đó bật agent ngay khi Unity khởi tạo component. Log cũ thiếu tên đối tượng để quy riêng từng cảnh báo.

Trong Tests/EditMode, HospitalGreyboxTests.cs biến đổi tám góc BoxCollider sang tọa độ thế giới để đo chính xác ghế đã xoay ở Reception. GameplayRepair07B1Tests.cs, HospitalPresentationTests.cs và Subject01710C1Tests.cs đối chiếu thiết kế 30 mạch, 33 đèn, đèn 202 cường độ 5, vật liệu D8_Watcher_AgedFabric và một Subject 017 ban đầu bất hoạt thuộc encounter. Căn cứ là các báo cáo 10B, 10D.7, 10D.8 và 10C.2D. Các phép kiểm tra số lượng, lối đi và dung sai vẫn có hiệu lực.

Ba tệp test bổ sung đã cập nhật là Floor03Power10BTests.cs, ReceptionArt10B2Tests.cs và PoweredReadability10B2ATests.cs. ApprovedCircuitExpectations.cs lấy đủ tham chiếu và 30 hàng từ checkpoint 10B6, áp đúng chênh lệch với checkpoint trước 10D14 ở mạch 8, 14, 18, 19, 20 và 27. Mạch 20 thuộc StairDetails. Bốn bài liên quan đều đạt. WatcherAI.cs đã được khôi phục nguyên byte. Hai script mới và hai tệp meta được liệt kê trong added-files.txt của checkpoint.

Checkpoint Checkpoints/Phase001_Recovery_20261203 lưu các tệp trước sửa. Các thư mục con tương ứng với thư mục ngay dưới Assets/_TheLastShift.

## Bản Windows và PlayMode

Build x64 bằng Unity 6000.5.6f1 trên bản QA đã đồng bộ. Tệp Builds/Windows/Phase001_ValidatedStartup/TheLastShift.exe mở được. Đã bấm Bắt đầu ca trực, nhìn thấy quầy tiếp nhận cùng HUD, xác nhận HospitalLevel 1920×1080 trong PlayerFinal.log. Đây là lần kiểm tra vào cảnh đầu tiên. Lượt PlayMode không lọc nạp cảnh nhiều lần rồi đóng Editor trước khi xuất Play.xml. Chưa xác định nguyên nhân kết thúc. Trên cấu hình cuối, PlayRecovery.xml ghi 9/9 đạt, gồm chuột hai trục, âm thanh, Pause/Resume, ưu tiên overlay, GameOver của hai địch qua Retry/New Game, ba tầng và Ending. LiveCriticalProgress.txt ghi 190/190. Lượt phụ trên bản trước khi tách component cũng đạt 4/4 (Route.xml).

## Hiệu năng và Settings

Reception ở Phase 00 ghi FPS trung bình / 1% low / khung chậm nhất lần lượt là 183,5 / 101,3 / 18,64 ms ở Gốc và 207,1 / 74,3 / 59,47 ms ở Low. Spike 59,468 ms nằm trong cửa sổ thứ sáu sau 120 khung làm nóng. Cửa sổ đó có 1% low 33,64 FPS. GPU và GC đều trả −1. Tổng bộ nhớ thấp hơn cửa sổ trước chưa chứng minh GC gây spike. Thiếu timeline CPU/GPU đồng bộ với khung lỗi. Chưa tối ưu hình ảnh khi chưa xác định được nguyên nhân.

Trong mã, chọn giới hạn cố định tắt VSync. Bật VSync đặt targetFrameRate về −1 và để màn hình quyết định nhịp. Bộ đếm lấy số khung chia thời gian thực. Chưa đo đủ 30/60/120/Unlimited, VSync, Gốc/Low và độ trễ đầu vào sau mở lại. Lượt Windows chạy đồng thời với QA Editor được loại khỏi so sánh. Chưa đủ ba lượt 60 giây mỗi kịch bản và mỗi chế độ, thiếu P95/P99, 0,1% low, CPU/GPU, RAM/VRAM và số khung vượt 33,33/50 ms trên toàn bản đồ. Chưa chứng nhận 60 FPS.

## Từng lỗi ban đầu

| Bài EditMode | Quan sát từ XML Phase 00 | Xử lý / kết quả |
|---|---|---|
| ArchitectureRefinementTests.RoomSignsAreCompactAndArchitectureHasNoRigidbodies | Accepted lower-floor budget; Floor03 and 10B2 art have independent bounded budgets Expected: less than 1000 But was: 1675 | FAIL · vượt trần lịch sử, chưa xác minh ngân sách thay thế |
| ContactAndUI07B2Tests.BaselineTestsRemainByteIdentical | Assets/_TheLastShift/Tests\EditMode\ArchitectureRefinementTests.cs Expected is <System.Byte[6623]>, actual is <System.Byte[6950]> Values differ at index [13] Expected: 10 But was: 13 | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| Ending07CEditTests.AllAcceptedBaselineTestSourcesRemainByteIdentical | Assets/_TheLastShift/Tests\EditMode\ArchitectureRefinementTests.cs Expected is <System.Byte[6623]>, actual is <System.Byte[6950]> Values differ at index [13] Expected: 10 But was: 13 | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| Ending07CEditTests.ProtectedWorldAndRuntimeSourcesRemainAtAcceptedBaseline | System.IO.FileNotFoundException : Could not find file "F:\Study\CongNgheMoi\CuoiKy\Phase00_QA_20261202\Assets\_TheLastShift\Documentation\Validation\Prompt07C\Backup\Assets__TheLastShift_Scripts_AI_Subject… | FAIL · 07C thiếu snapshot của script Subject 017 ra đời sau |
| EnvironmentFoundationTests.ShadowAndObjectBudgetsArePreserved | Expected: less than 1000 But was: 1318 | FAIL · vượt trần lịch sử, chưa xác minh ngân sách thay thế |
| Floor01Density10B3BTests.EveryOriginalTransformColliderAndRuntimeComponentIsUnchanged | EnvironmentRoot/Hospital/Floor02/Room202_Operating/OperatingTable UnityEngine.BoxCollider Expected string length 345 but was 405. Strings differ at index 288. Expected: "...dVersion":"3","m_Size":{"x":1.0,… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| Floor01Density10B3BTests.MeaningfulSceneBudgetsReplaceNoHistoricalGoldenCount | Documented editor scene ceiling, not FPS certification Expected: less than or equal to 1200 But was: 1243 | FAIL · vượt trần lịch sử, chưa xác minh ngân sách thay thế |
| Floor01Density10B3BTests.NewComponentsAreOnlyFloorOneVisualsAndSimpleSolidColliders | Expected: True But was: False | PASS · EditScoped.xml, khớp cấu hình và phạm vi đã duyệt |
| Floor01Density10B3BTests.UpperFloorsAndAllLightingAudioUIAIAreByteIdentical | EnvironmentRoot/Hospital/Floor02/Structure/WallNorthCorridor_Segment0 String lengths are both 1175. Strings differ at index 501. Expected: "...s":[{"fileID":2100000,"guid":"2d834367d432a8b4fb5ea6de5944..."… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| Floor02Medical10B4Tests.AllOriginalTransformsAndGameplayOwnersAreByteIdentical | EnvironmentRoot/Hospital/ArchitectureRefinement/InspectionLighting/Corridor2_2 UnityEngine.Transform Expected string length 307 but was 339. Strings differ at index 64. Expected: "..."2","m_LocalRotation":… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| Floor02Medical10B4Tests.FloorOneFloorThreeAndAllAcceptedArtRemainUnchanged | EnvironmentRoot/Hospital/Floor01/Structure/WallNorthCorridor_Segment0 String lengths are both 1175. Strings differ at index 501. Expected: "...s":[{"fileID":2100000,"guid":"c83bd7017cf9a4c4cba7fae9a816..."… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| Floor02Medical10B4Tests.GlobalBudgetsAreNotIncreasedAndNoLightsOrListenersAreAdded | Expected: less than or equal to 1200000 But was: 1482807 | FAIL · vượt trần lịch sử, chưa xác minh ngân sách thay thế |
| Floor02Medical10B4Tests.NewComponentsAreVisualsSimpleCollisionAndJustifiedLocalCarvingOnly | Expected: True But was: False | PASS · EditScoped.xml, khớp cấu hình và phạm vi đã duyệt |
| Floor02Medical10B4Tests.OriginalCollidersAreRetainedAndOnlyApprovedFurnitureBoundsAreRefined | EnvironmentRoot/Hospital/Floor03/Room302_Observation/Landmark302_ControlLedge Expected: True But was: False | FAIL · cần đối chiếu phạm vi assertion với scene hiện hành |
| Floor03FoundationTests.ExistingSceneComponentsPreservedExceptNamedStairCapsAndParentChildList | EnvironmentRoot/Hospital/Floor02/Room202_Operating/OperatingTable Expected: instance of <UnityEngine.Transform> But was: <UnityEngine.BoxCollider> | FAIL · cần đối chiếu phạm vi assertion với scene hiện hành |
| Floor03FoundationTests.NewWingHasOnlyGeometryAndHarmlessMarkers | Expected: 12 But was: 11 | PASS · EditScoped.xml, khớp cấu hình và phạm vi đã duyệt |
| Floor03Power10BTests.First18CircuitReferencesAndValuesAreUnchanged | Expected and actual are both <System.String[18]> Values differ at index [8] Expected string length 170 but was 216. Strings differ at index 69. Expected: "...3245feecf4073-1806461113-0/2/10/null/{"r":0.217… | PASS · đối chiếu checkpoint và kiểm thử lại |
| Floor03Power10BTests.NewLightsAreIsolatedFromEveryLegacyRendererAndHaveNoShadows | Expected: 2 But was: 3 | FAIL · cần đối chiếu phạm vi assertion với scene hiện hành |
| Floor03Power10BTests.OneControllerHasOriginal18And12UniqueNewLights | Expected: True But was: False | PASS · đối chiếu checkpoint và kiểm thử lại |
| Floor03Power10BTests.OriginalTransformsAndStairCollidersMatchCheckpoint | EnvironmentRoot/Hospital/Floor02/Room202_Operating/OperatingTable Expected string length 345 but was 405. Strings differ at index 288. Expected: "...dVersion":"3","m_Size":{"x":1.0,"y":1.0,"z":1.0},"m_Cent… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| Floor03Research10B5Tests.EveryOriginalComponentAndEveryProtectedSystemIsPreserved | EnvironmentRoot/Hospital/Floor01/Structure/WallNorthCorridor_Segment0 UnityEngine.MeshRenderer String lengths are both 1175. Strings differ at index 501. Expected: "...s":[{"fileID":2100000,"guid":"c83bd70… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| Floor03Research10B5Tests.GlobalAndOriginalWingBudgetsRemainUnchanged | Expected: less than or equal to 1200000 But was: 1482807 | FAIL · vượt trần lịch sử, chưa xác minh ngân sách thay thế |
| Floor03Research10B5Tests.NewComponentsAreOnlyRoomLocalVisualsAndSimpleSolids | LandingFixture_Mount10D11 Expected: True But was: False | PASS · EditScoped.xml, khớp cấu hình và phạm vi đã duyệt |
| Floor03Research10B5Tests.ObservationPaneAndStairCollidersRemainByteIdentical | EnvironmentRoot/Hospital/CentralStaircase/Floor_MidLanding String lengths are both 1176. Strings differ at index 502. Expected: "...s":[{"fileID":2100000,"guid":"ee20881c99caf02418e90925fa5c..." But was: "… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| GameplayRepair07B1Tests.AllSevenCorridorCircuitsHaveVisiblePoweredDiffusers | Expected: 18 But was: 30 | PASS · đã sửa như mô tả trên |
| HospitalGreyboxTests.ReceptionEntranceAndCorridorConnection_AreRealOpenings | Lobby connection: Solid_WaitingBenchExtra Expected: <empty> But was: < "Solid_WaitingBenchExtra" > | PASS · đã sửa như mô tả trên |
| HospitalPresentationTests.ArtHasNoCollidersRigidbodiesOrAdditionalRendererBudget | Expected: 705 But was: 1243 | FAIL · vượt trần lịch sử, chưa xác minh ngân sách thay thế |
| HospitalPresentationTests.EveryPreviousColliderKeepsPoseSizeAndActivation | System.ArgumentException : An item with the same key has already been added. Key: EnvironmentRoot[0]/Hospital[0]/Floor03[9]/Presentation10B5[10]/Experiment303[0]/BoxCollider | FAIL · khóa đường dẫn và loại trùng giữa các component |
| HospitalPresentationTests.ExistingSourcesAndTestsAreUnchanged | Assets/_TheLastShift\Scripts\Environment\EnvironmentAudioController.cs Expected is <System.Byte[8257]>, actual is <System.Byte[8462]> Values differ at index [1921] Expected: 59 But was: 44 | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| HospitalPresentationTests.OptionalAudioRemainsNullSafeAndSingleOwnersRemain | Expected: 21 But was: 33 | PASS · đã sửa như mô tả trên |
| HospitalPresentationTests.PresentationRestoresTheAuthoritativePoweredLight | Expected: 2.79999995f +/- 0.00100000005f But was: 5.0f | PASS · đã sửa như mô tả trên |
| HospitalPresentationTests.WatcherRootPerceptionAndBodyCollisionRemainSeparate | Expected string length 14 but was 21. Strings differ at index 0. Expected: "Watcher_Fabric" But was: "D8_Watcher_AgedFabric" -----------^ | PASS · đã sửa như mô tả trên |
| PoweredReadability10B2ATests.AllTwelveFloor03SourceComponentsAndTransformsAreUnchanged | EnvironmentRoot/Hospital/Floor03/PoweredLighting03/F3_StairWest_Fixture Expected string length 324 but was 297. Strings differ at index 63. Expected: "...:"2","m_LocalRotation":{"x":0.0,"y":0.0,"z":0.70710… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| PoweredReadability10B2ATests.CollidersMeshesGameplayAudioAndCameraAreByteIdentical | EnvironmentRoot/Hospital/Floor02/Corridor/Floor_Corridor / UnityEngine.MeshFilter String lengths are both 95. Strings differ at index 50. Expected: "...4300000,"guid":"f40149f14120ced4e9e647320f0d9eff","ty… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| PoweredReadability10B2ATests.CorrectCoverageAndNativeUrpLayersAreUsedWithoutShadows | Expected: Point But was: Spot | PASS · EditScoped.xml, khớp cấu hình và phạm vi đã duyệt |
| PoweredReadability10B2ATests.NoComponentsAddedRemovedOrAssetsRepositioned | Expected: 3787 But was: 5353 | FAIL · cần đối chiếu phạm vi assertion với scene hiện hành |
| PoweredReadability10B2ATests.OnlyFiveExistingLightConfigurationsChanged | Expected string length 1319 but was 1333. Strings differ at index 194. Expected: "...:0.6000000238418579,"m_Range":7.0,"m_SpotAngle":30.0,"m_In..." But was: "...:0.6000000238418579,"m_Range":5.199999809265… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| PoweredReadability10B2ATests.RendererChangesOnlyAddLocalLayerBitsAndRetainGeometryAndMaterials | EnvironmentRoot/Hospital/Floor01/Structure/WallNorthCorridor_Segment0 String lengths are both 1178. Strings differ at index 504. Expected: "...s":[{"fileID":2100000,"guid":"c83bd7017cf9a4c4cba7fae9a816..."… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| PoweredReadability10B2ATests.ThirtyReferencesAllEmergencyValuesAndUnrelatedGainsArePreserved | Expected: 10.0f But was: 19.0f | PASS · đối chiếu checkpoint và kiểm thử lại |
| ReceptionArt10B2Tests.EveryOriginalComponentAndGameplayPropertyRemains | EnvironmentRoot/Hospital/Floor02/Room202_Operating/OperatingTable UnityEngine.BoxCollider Expected string length 345 but was 405. Strings differ at index 288. Expected: "...dVersion":"3","m_Size":{"x":1.0,… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| ReceptionArt10B2Tests.Floor03VisualsAreUnchangedFrom10B2Checkpoint | EnvironmentRoot/Hospital/Floor03/StairContinuation_02_to_03/Floor02_TransferLanding String lengths are both 1175. Strings differ at index 501. Expected: "...s":[{"fileID":2100000,"guid":"ee20881c99caf02418… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| ReceptionArt10B2Tests.ThirtyCircuitGainsReferencesAndOrderingAreIdentical | Expected and actual are both <System.String[30]> Values differ at index [8] Expected string length 170 but was 216. Strings differ at index 69. Expected: "...3245feecf4073-1806461113-0/2/10/null/{"r":0.217… | PASS · đối chiếu checkpoint và kiểm thử lại |
| Subject01710C1Tests.HospitalStillContainsNoSubject017InstanceAndTheRevealMarkerIsUntouched | Expected: <empty> But was: < <Body (UnityEngine.SkinnedMeshRenderer)> > | PASS · đã sửa như mô tả trên |
| VisualOptimization10B6Tests.HeroesAndEveryWatcherVisualRemainUntouched | EnvironmentRoot/Hospital/Floor03/Presentation10B5/Experiment303 String lengths are both 1596. Strings differ at index 501. Expected: "...s":[{"fileID":2100000,"guid":"9dba4478cff77d7488842e9d376b..." But w… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |
| VisualOptimization10B6Tests.NoSceneObjectsComponentsCollidersOrRuntimeOwnersAreAdded | Expected: 4724 But was: 5353 | FAIL · cần đối chiếu phạm vi assertion với scene hiện hành |
| VisualOptimization10B6Tests.OriginalBudgetHasRealHeadroomWithoutChangingRendererPhysicsLightLimits | Expected: less than or equal to 1200000 But was: 1482807 | FAIL · vượt trần lịch sử, chưa xác minh ngân sách thay thế |
| VisualOptimization10B6Tests.OriginalTransformsPhysicsGameplayLightingAndPowerOwnersAreByteIdentical | EnvironmentRoot/Hospital/Floor01/Structure/WallNorthCorridor_Segment0 UnityEngine.MeshRenderer String lengths are both 1175. Strings differ at index 501. Expected: "...s":[{"fileID":2100000,"guid":"c83bd70… | FAIL · khác bản đã lưu, cần xác minh từng ngoại lệ |

Bằng chứng trong Validation/Phase001 gồm EditRecovery.xml, PlayRecovery.xml, Route.xml, Route190.txt và PlayerFinal.log. Bài bảo toàn mã Watcher 07A đạt lại. SHA-256 EXE cuối: E0F2357D8E9DB65FC9F144E51124E3B366089DE2D8496979070510E2282C8596.
PlayerFinal.log ghi 0 cảnh báo tạo agent hoặc lỗi tìm NavMesh khi vào Reception. PresentMon có sẵn trên máy trả mã 1, không xuất CSV ở phép thử 5 giây. Không thể suy ra P99 từ số liệu gộp theo 600 khung.

## Kiểm tra Windows bổ sung ngày 03/12

Bản đo riêng ở ../Phase001_BenchmarkQA dùng cùng scene và mã gameplay, productName riêng để cô lập PlayerPrefs. Thời gian giữa hai khung được lấy từ đồng hồ đơn điệu, CPU tính theo số lõi trung bình sử dụng. RAM tiến trình trả 0 và GPU trả −1 nên hai cột này chưa có giá trị đo hữu dụng. Main Menu làm nóng 3 giây, đo 10 giây để xác minh Settings. Ở preset Gốc, VSync tắt, đo được 30,01 / 60,01 / 120,01 / 1.284,44 FPS ứng với 30 / 60 / 120 / Unlimited.

**VSync cửa sổ 1080p chưa đạt trên máy thử.** Game đã đặt vSyncCount = 1 và targetFrameRate = −1 nhưng vòng lặp Main Menu vẫn đạt 1.216,55 FPS. Player Log có cảnh báo Direct3D về đồng bộ dọc và chuyển thời gian sang đồng hồ CPU. Đây là FPS ứng dụng, chưa đo được số khung màn hình hiển thị. Cần so với chế độ toàn màn hình và thông số driver trước khi quy lỗi cho mã game.

Lượt PlayMode toàn bộ lần thứ hai dừng với mã 3. Unity Test Runner ghi “Playmode tests were aborted because the player was stopped”, sau đó cảnh báo còn cấp phát JobTempAlloc khi đóng Editor. Chưa xác định ai dừng PlayMode hay hệ thống nào sở hữu cấp phát. Các kết quả 9/9 và 190/190 ở trên vẫn là kết quả hồi quy tập trung. Hai bài EditMode về đèn cầu thang đang được đối chiếu với vị trí gá và góc chiếu 10D.11B; số 323/360 là lần chạy trọn bộ trước hai sửa đổi đó.

Dữ liệu benchmark theo cấu hình được ghi vào ../Phase001_BenchmarkQA/Measurements (đường dẫn tính từ gốc dự án). Mỗi CSV lưu số khung, thời gian thực, FPS, hai mức low, P95, P99, max và số khung chậm. Các góc phòng dùng camera cố định và trạng thái điện thiết lập có kiểm soát. Người chơi ở Reception suốt phần đo góc phòng, nên các hàng đó không xác minh truy đuổi hay streaming trên tuyến đi bộ.

Đã hoàn thành 10 cấu hình Main Menu ở 1080p. Bảng từng cấu hình có tại [WindowsSettings1080p.csv](Validation/Phase001/WindowsSettings1080p.csv). Ở Low, VSync tắt cho 30,01 / 60,01 / 119,99 FPS khi chọn 30 / 60 / 120. Bật VSync ở Low cũng phát cảnh báo Direct3D và vòng lặp đạt 1.243,60 FPS. Chỉ tiêu FPS thấp của các phòng phải lấy từ lượt đo phòng riêng.

### Phạm vi sai khác còn mở

HospitalLevel.unity trùng SHA-256 với trường after trong SceneAudit.json của 10D.14 (606301b4f0c998903c598b453a35fcd6104871cdca65aeba8348290bb33b5ca9). Vì vậy, các sai khác về block lưu trực tiếp trong scene giữa 06B–10B và scene hiện tại đã có trước đợt recovery. Hash scene không bảo vệ nội dung của prefab, material hoặc script nằm ngoài scene.

- **Lỗi công cụ kiểm thử đã chứng minh.** EveryPreviousColliderKeepsPoseSizeAndActivation dùng khóa đường dẫn + loại collider. Đối tượng có hai collider cùng loại làm ToDictionary ném ngoại lệ trước khi so sánh hình học. ProtectedWorldAndRuntimeSourcesRemainAtAcceptedBaseline duyệt cả script Subject017Approach ra đời sau 07C rồi tìm tệp 07C cùng tên. Test này cần kê khai đúng phạm vi của snapshot.
- **Ngân sách chưa đạt.** XML đếm 1.243 renderer và 1.482.807 tam giác theo cách duyệt MeshFilter đang bật của bộ 10B. Trần tương ứng là 1.200 và 1.200.000. Số này dùng phương pháp khác với 903 renderer hoạt động và 18.553.127 tam giác instance trong After_Context của 10D.14. Chưa có cơ sở nâng trần chỉ để test đạt.
- **Cấu hình hiển thị.** Windows báo màn hình đang chạy 1920×1080, 144 Hz qua RTX 4050 Laptop. Cả hai lượt VSync ON vượt 1.200 vòng lặp ứng dụng mỗi giây. Điều này xác nhận giới hạn theo refresh không hoạt động ở chế độ cửa sổ đã đo. Driver báo 5.921 MB dung lượng VRAM; chưa đo VRAM sử dụng từng kịch bản.

### Kết quả đo theo từng phòng

CSV [WindowsMap1080p.csv](Validation/Phase001/WindowsMap1080p.csv) cập nhật sau mỗi cửa sổ đo đầy đủ. Reception 101 mất điện, lượt đầu ở giới hạn 60: 3.600 khung trong 60,005 giây, trung bình 59,99 FPS, 1% low 59,04 FPS, 0,1% low 58,18 FPS, P95 16,810 ms, P99 16,868 ms, max 17,401 ms, 0 khung vượt 33,33 ms. Đây mới là một lượt. Số RAM trong tiến trình Unity bằng 0 nên không sử dụng; một lần đọc trực tiếp từ Windows ghi working set 676.134.912 byte, private memory 1.237.000.192 byte. Mẫu riêng của NVIDIA báo 12% tải GPU và 1.753 MiB bộ nhớ trên toàn GPU.

Hai sửa đổi bổ sung ở HospitalPresentationTests.cs và Ending07CEditTests.cs phân biệt collider bằng thứ tự trong các component cùng loại và duyệt danh mục 39 script thực sự có trong checkpoint 07C. Các phép so sánh từng byte hoặc từng thuộc tính vẫn còn nguyên. Chờ lượt EditMode sau sửa.


### Kết quả Windows 1080p đã hoàn tất

Ở mức Gốc, giới hạn 60 FPS và tắt VSync, đủ 54 lượt của 18 kịch bản, mỗi kịch bản 3 lần. Cả 54 lượt đạt đồng thời hai mục tiêu. 1% low thấp nhất 57,80 FPS ở Inventory. P99 cao nhất 16,887 ms ở Archives. Khung chậm nhất 28,794 ms ở Inventory. Không có khung trên 33,33 ms. Các mẫu chứa menu, các góc cố định hai tầng, UI và Ending. Chưa đủ dữ liệu để áp dụng kết quả này cho hai địch đang di chuyển hoặc khi tải cảnh. Cột GPU âm là bộ đếm không khả dụng. [Dữ liệu từng lượt](Validation/Phase001/WindowsMap1080p.csv)

Lượt Unlimited ban đầu chỉ ghi xong Main Menu. Phiên đo đầy đủ tiếp theo ghi riêng để tránh ghép trùng. Lượt EditLatest xác nhận hai kiểm tra vị trí và độ phủ đèn đã đạt. Hai kiểm tra baseline về collider và script đã chạy qua bước lập danh mục và vẫn phát hiện sai khác. [XML 360 bài](Validation/Phase001/EditLatest.xml)

SHA-256 bản Windows đã mở tại Reception, theo thứ tự tệp TheLastShift.exe, TheLastShift_Data/Managed/TheLastShift.Runtime.dll và TheLastShift_Data/level1:

~~~text
E0F2357D8E9DB65FC9F144E51124E3B366089DE2D8496979070510E2282C8596
09F80631976C859064A8103A8808D33FEAFD3EA081D31F2930297341613EE461
BADE00170D80E5196BD3466EBF9B9048B25616A0152EBBA90D5CC84C1087448D
~~~


### Lượt EditMode cuối sau khi đối chiếu ba đợt bổ sung nội thất

Floor01Density10B3BTests.cs, Floor02Medical10B4Tests.cs và Floor03Research10B5Tests.cs hiện kiểm tra chính xác tập component thuộc từng đợt thêm nội thất. Danh mục được dựng từ chênh lệch giữa hai checkpoint lịch sử liên tiếp. Ba tập có 709, 204 và 24 ID. Kiểm tra loại component, collider, phạm vi sở hữu và carving vẫn có hiệu lực. Cả ba bài đạt. Lượt đầy đủ đạt 328/360 trong 102,43 giây, 32 bài lỗi, 0 bỏ qua. [XML cuối](Validation/Phase001/EditScoped.xml)

### Unity Profiler trong Windows Development Player

Bốn capture riêng ở Reception, 1080p Unlimited, gồm nạp cảnh và đứng yên sau 10 giây làm nóng ở cả Gốc và Low. Đã đọc lại các tệp raw bằng Unity Profiler. Khung nạp nặng nhất là 196,198 ms ở Gốc và 146,997 ms ở Low. Có Mono.JIT và GC trong các khung này, nhưng mẫu GC dài nhất chỉ 0,908 và 0,843 ms. Sau làm nóng, max lần lượt 3,601 và 8,168 ms. Ở khung 8,168 ms, WatcherContactAnimator.LateUpdate chiếm 5,653 ms trên main thread, không ghi nhận GC. Animator vẫn xử lý mesh 12.097 đỉnh khi camera ở Reception. Đây là chi phí quan sát được trong capture mới. Chưa tái hiện hoặc quy được spike lịch sử 59,468 ms cho animator. Các capture có overhead của Development Player và Profiler. [Bảng CPU và marker](Validation/Phase001/ProfilerReception1080p.csv)

Dữ liệu thô và các bảng từng khung lưu trong thư mục QA cạnh dự án, Phase001_BenchmarkQA/Measurements/profile. Kiểm tra bằng Frame Debugger, độ trễ đầu vào vật lý và bộ nhớ dài hạn còn thiếu.

<!-- recovery-queue-results -->

Đo bổ sung đã lưu enemyCapped 6 lượt, enemyUnlimited 6 lượt, receptionLow 3 lượt, receptionOriginal 3 lượt. PlayMode theo lớp đã ghi 40 đạt, 1 lỗi trong 41 bài đã có XML. Chỉ đếm lượt đo đã ghi và bài có kết quả. Trạng thái toàn phase vẫn FAIL.
