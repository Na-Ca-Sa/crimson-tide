# Tích hợp Roof Fade và Canopy Fade

Mở `Assets/Scenes/Map_Development.unity`. `Building_Roofs` chứa `CrimsonTide.RoofFadeController` và sáu nhóm mái từ `House_01_Roof` đến `House_06_Roof`. GameObject `Canopy Fade` chứa `CrimsonTide.CanopyFadeController`. Mỗi controller có trường **Target** riêng và cả hai có thể đọc cùng một Transform.

## Gán vị trí chân nhân vật

- Với nhân vật có sẵn trong scene, tạo hoặc dùng Transform đại diện cho điểm chân trên mặt đất. Gán Transform này vào **Target** của cả hai controller. Dùng một GameObject con nếu pivot của nhân vật nằm ở giữa thân.
- Với nhân vật spawn lúc chạy, gán tham chiếu hai controller cho hệ thống spawn. Gọi hai phương thức tương ứng khi nhân vật xuất hiện hoặc rời scene. Dùng đúng Transform của nhân vật đang despawn, kể cả khi một nhân vật mới đã spawn.

```csharp
// Khi spawn hoặc respawn
roofFade.SetTarget(playerFeet);
canopyFade.SetTarget(playerFeet);

// Khi despawn hoặc đưa nhân vật về pool
roofFade.ClearTarget(playerFeet);
canopyFade.ClearTarget(playerFeet);
```

Cả hai controller thuộc namespace `CrimsonTide`. Scene bàn giao để trống Target. Khi chưa có nhân vật hoặc target đã bị hủy, mái và tán hiển thị theo độ đục ban đầu.

## Tinh chỉnh và va chạm

- **Roof Fade** chỉ điều khiển alpha của mái tương ứng. `Hide Duration` mặc định 0,40 giây để mờ về alpha 0. `Reveal Duration` mặc định 0,45 giây để phục hồi. `Entry Margin` mặc định 0,16 đơn vị. Điểm chân phải vào sâu hơn ngưỡng này để kích hoạt, còn mái đang ẩn giữ trạng thái tới mép sàn. Vùng kích hoạt được lưu theo dấu chân sàn từng nhà, kể cả Nhà 01 nhiều nhánh.
- **Canopy Fade** làm mờ các tán đang che điểm chân. Xem [CANOPY_FADE_HANDOFF.md](CANOPY_FADE_HANDOFF.md) để chỉnh độ mờ, tốc độ và vùng đệm của tán.
- Hai hiệu ứng chỉ đọc Transform. Nếu nhân vật điều khiển bằng vật lý, dùng Rigidbody2D và Collider2D theo hệ thống di chuyển của nhóm. Với Rigidbody2D Dynamic cho top-down, đặt Gravity Scale về 0 và tắt Is Trigger trên Collider2D va chạm chính. Kiểm tra layer nhân vật va chạm với **Map** cho tường, nội thất, thân cây và **Water** cho biên biển. Sorting Layer điều khiển thứ tự vẽ, độc lập với Physics Layer. Mỗi nhóm mái dùng Sorting Layer **Default**, Order **11**.

## Kiểm thử khi ghép nhân vật thật

Bản thử đã đi qua cửa, đứng sát ngưỡng, đi dọc tường ngoài và chuyển giữa Nhà 05 và Nhà 06 với collider bán kính 0,22. Điểm thử cạnh Nhà 01 giữ nguyên cả bốn mảng mái. Khi ghép nhân vật thật, kiểm tra lại vị trí chân, thứ tự vẽ, tỷ lệ collider và luồng respawn, đặc biệt tại cửa và khi nhân vật đứng dưới mái và tán cùng lúc.
