# 修复人物头像中的sprite
需要把sprite切成25个独立帧  
> 已实现（2026-09-20）：8 张立绘按 5×5 网格切为各 25 帧（Multiple 精灵），`CustomerView` 按耐心 25s/25 帧逐帧播放。

# Shop场景中水果物品格子下的字体改为白色
> 已实现：`WjSceneBuilder.CreateShopSlot` 的 `ValueLabel` 改用白色（`TextColor`）。

# 果盘中的水果不要有体积缩放，需要添加当前容量的提示
> 已实现：`PlatterView` 水果固定尺寸（不再按 √体积缩放）；果盘右侧常驻「果盘 已用/总容量 格」提示。
