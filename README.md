# Block Breaker

> A Unity 2D brick-breaker practice game with three levels, written in C# as tutorial practice.

Unity 2D 打磚塊練習專案,共三個關卡。這是跟著教學做的練習 (repo 描述為 "Tutorial practice")。2021 年 4 月提交到 GitHub,`.meta` 檔記錄的檔案建立時間是 2018 年 1 月。

## 內容

- 用滑鼠左右移動擋板,按下滑鼠左鍵發球 (`Paddle.cs`、`Ball.cs`)。
- 磚塊可以設定要打幾下才會碎。每被打一下就換一張破損圖,碎掉時噴出和磚塊同色的煙霧粒子 (`Brick.cs`)。
- 可破壞的磚塊全部打完就進下一關,球掉到底就進 Lose Screen (`LevelManager.cs`、`LoseCollider.cs`)。
- 背景音樂用單例加 `DontDestroyOnLoad` 跨場景持續播放 (`MusicPlayer.cs`)。
- `Paddle.cs` 有 `IsAutoPlay` 開關,打開後擋板自動跟著球走,方便測試關卡。

## 學到的東西

- 2D 物理碰撞與觸發器 (`OnCollisionEnter2D`、`OnTriggerEnter2D`)。
- 用靜態計數 `Brick.breakableCount` 判斷過關。
- 場景切換、Prefab、粒子與音效。

## 技術

Unity 2020.3.3f1、C#、Unity UI。

## 執行方式

1. 用 Unity 2020.3.3f1 開啟專案資料夾。
2. 開啟 `Assets/_Scenes/Start Menu.unity`。
3. 按 Play。

場景順序為 Start Menu、Level_01、Level_02、Level_03、Win Screen、Lose Screen。
