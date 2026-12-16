# Tích hợp nước nông trong Crimson Tide

Scene chính là `Assets/Scenes/Map_Development.unity`. Trong nhóm **Swamp Water Gameplay**, **Shallow Water Region** giữ dữ liệu độ sâu, **Deep Water Closed Boundaries** chặn lối xuống nước sâu và **Shallow Water Footsteps** tạo hiệu ứng gợn nước. **Outer Swamp Terrain Limit** giữ nhân vật bên trong mép Bắc và hai sườn của khu vực đầm lầy.

## Gán nhân vật

1. Dùng Transform đại diện cho chân nhân vật trên mặt đất. Nếu pivot nằm cao hơn, dùng một GameObject con ở chân.
2. Nếu nhân vật có sẵn trong scene, gán Transform vào **Target** của `CrimsonTide.ShallowWaterInteraction`. Dùng cùng Transform cho Roof Fade và Canopy Fade.
3. Khi tạo nhân vật bằng hệ thống spawn, truyền ba tham chiếu controller vào mã tích hợp:

```csharp
// Khi spawn hoặc respawn
shallowWater.SetTarget(playerFeet);
roofFade.SetTarget(playerFeet);
canopyFade.SetTarget(playerFeet);

// Khi despawn hoặc đưa nhân vật về pool
shallowWater.ClearTarget(playerFeet);
roofFade.ClearTarget(playerFeet);
canopyFade.ClearTarget(playerFeet);
```

Các controller dùng namespace `CrimsonTide`. Việc xóa Target cũ chỉ có hiệu lực nếu Transform truyền vào vẫn là Target hiện tại. Có thể để trống Target trong scene bàn giao. Xem [ROOF_FADE_HANDOFF.md](ROOF_FADE_HANDOFF.md) và [CANOPY_FADE_HANDOFF.md](CANOPY_FADE_HANDOFF.md) cho các thông số của hai hệ thống fade.

## Độ sâu, va chạm và hiệu ứng

- `SwampWaterRegion.DepthAt(worldPosition)` trả về `Land`, `Shallow` hoặc `Deep` theo dữ liệu phân vùng đầm lầy. Ngoài đầm lầy, kể cả hồ và biển, hàm này trả về `Land` vì dữ liệu chỉ bao phủ khu vực đầm lầy. Khi chọn điểm spawn trong đầm lầy, kiểm tra cả độ sâu và khoảng trống cho Collider2D của nhân vật.
- Các vòng biên nước sâu dùng Physics Layer **Water**. Thân cây và giới hạn đất đầm lầy dùng **Map**. Nếu nhân vật dùng layer riêng, kiểm tra hai cặp va chạm trong Physics 2D Layer Collision Matrix. Nhân vật thử dùng Rigidbody2D Dynamic, Gravity Scale 0 và CircleCollider2D bán kính 0,22.
- Gợn xuất hiện khi bước vào nước nông và sau mỗi 0,65 đơn vị di chuyển. Gợn tồn tại 0,82 giây và dùng pool tối đa 16 sprite. Component đọc vị trí chân và điều khiển sprite hiệu ứng, không yêu cầu trigger và không tác động lên bộ điều khiển nhân vật.
- Có thể chỉnh khoảng cách bước, tuổi thọ, màu, kích thước và Sorting Order trong Inspector. Gợn dùng Sorting Layer **Default**, Order **5**. Giữ renderer nhân vật phía trên gợn và kiểm tra thứ tự khi ghép nhân vật thật.

## Kiểm tra khi tích hợp

Đã kiểm tra trong Unity ba tuyến có nước nông, đường biên của 14 vùng nước sâu và hành vi gợn khi vào, đi, đứng yên và rời nước. Với nhân vật thật, kiểm tra lại mép lạch hẹp, tốc độ di chuyển, thứ tự vẽ và điểm chân khi spawn hoặc respawn. Sprite nước đầm lầy, dữ liệu độ sâu và biên collider dùng cùng một phân vùng đã duyệt. Khi chỉnh hình dạng vùng nước, cập nhật cả ba để hình ảnh và gameplay tiếp tục khớp nhau.
