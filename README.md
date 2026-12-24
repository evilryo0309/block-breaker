# Block Breaker

> A 2018 Unity practice game, remade in 2026 as a browser game: four levels of bricks in rings, touch controls, and a look of its own.

**[在瀏覽器裡玩](https://evilryo0309.github.io/demos/block-breaker/)** · [Play in English](https://evilryo0309.github.io/demos/block-breaker/?lang=en) · [作品頁 Work page](https://evilryo0309.github.io/work/block-breaker/) · [自己跑 Run it yourself](#自己跑)

2018 年上 Unity 課時做的打磚塊練習，2026 年重做成瀏覽器遊戲。玩法一樣：移動擋板，把球打回去，打完所有磚塊就過關。畫面、聲音和關卡全部重來，磚塊從一排一排變成繞著轉盤的環。

![球打掉一圈一圈的磚塊，中間的轉盤往前走，分數寫在盤面上](docs/play.gif)

## 玩法

- 手機：左右拖曳移動擋板，點一下發球。
- 電腦：擋板跟著滑鼠走，也可以用方向鍵或 A、D。點一下或按空白鍵發球。
- 暫停：按右上角的暫停鈕，鍵盤是 Esc 或 P。可以繼續、這關重來，或回到標題。離開網頁再回來也會停在這裡。
- 手機要直著拿。橫拿時畫面太矮，遊戲會停下來請你轉直，轉直就能接著玩。平板直拿、橫拿都能玩，一關玩到一半轉了方向，可以轉回去接著玩，也可以用新的方向重玩這關。
- 球落在擋板的哪裡，決定它往哪個方向飛：越靠邊，角度越斜。
- 磚塊亮著幾條，就還要打幾下。暗色、有刻度的磚塊打不掉。
- 球碰到擋板之前連續打掉的磚塊，一塊比一塊值錢，最多十倍。過關時每剩一顆球加 500 分。
- 四關：雙環、內環、轉動的牆、鐘擺。三顆球都掉了就結束，再試一次會從同一關開始。
- 系統設定「減少動態」時，沒有震動、停格和碎片。

## 和 2018 年的版本差在哪

| | 2018 | 2026 |
| --- | --- | --- |
| Unity | 2020.3.3f1 | 6000.7.1f1 (Unity 6.7 LTS) |
| 在哪裡玩 | Unity 編輯器 | 瀏覽器，手機和電腦 |
| 關卡 | 三關，一排一排的磚塊 | 四關，會轉的環 |
| 球 | 掉一顆就結束 | 每關三顆 |
| 分數 | 沒有 | 有，連續打掉的磚塊一塊比一塊高分 |
| 自動玩 | 測試用的開關 `IsAutoPlay` | 標題畫面後面就是它在玩 |
| 圖、字型、聲音 | 大多是課程附的檔案 | 程式畫的圖、程式合成的聲音、開放授權的字型 |
| 規則的測試 | 沒有 | 有，不用打開 Unity 編輯器的視窗 |

前三關從 2018 年的三關長出來。第一關是同樣的兩排，各十四塊。第二關再加上同樣的六塊，每塊要打三下。第三關也有那六塊，還有同樣的七塊打不掉的磚塊，中間多了一圈新的。第四關是新的。

原作留在這個 repo 的歷史裡，最後一個 commit 是 [`61ee4db`](https://github.com/evilryo0309/block-breaker/tree/61ee4db818d0e9d90a2d1f4db54e2b3c51f25978)。

### 球不會卡住

打磚塊最容易壞的地方，是球在兩面牆中間一直來回，永遠不下來。這裡有三條規則防止它，都在 `Assets/BlockBreaker/Rules/Round.cs`：

1. 每次反彈都隨機偏一點點，跟 2018 年的版本一樣。
2. 反彈之後不會太接近水平。
3. 球 4 秒沒碰到擋板，也沒碰到打得掉的磚塊，就會往下彎，越久彎得越多。

`StuckBallTests` 把球丟進幾種會卡住的情況來檢查。其中一種是整圈打不掉的磚塊，球在它上面，用 300 個不同的亂數各玩一次，每次都要在 10 秒內回來。拿掉任何一條規則，測試就不會過。

## 程式怎麼分

| 資料夾 | 內容 | 用到 Unity 嗎 |
| --- | --- | --- |
| `Assets/Kit/Core` | 可以重用的規則：曲線、停格、關卡流程、暫停、分數、圖形、聲音合成 | 沒有 |
| `Assets/Kit/Unity`、`Assets/Kit/Web` | 可以重用的外層：畫圖、觸控、播放、網頁建置 | 有 |
| `Assets/BlockBreaker/Rules` | 這個遊戲的規則：球、擋板、磚塊、關卡、一場遊戲 | 沒有 |
| `Assets/BlockBreaker/View` | 把規則畫到螢幕上 | 有 |
| `tools` | 測試、建置、自動試玩 | |

沒有用到 Unity 的資料夾在 `.asmdef` 設了 `noEngineReferences`，不小心用到就編譯不過。

`Assets/Kit` 和 `tools` 來自 [Laser Defender](https://github.com/evilryo0309/laser-defender) 的重做版，風格表也在那裡：[STYLE.md](https://github.com/evilryo0309/laser-defender/blob/main/docs/style/STYLE.md)。

### 換一種樣子

畫面全部在一個 `Look` 裡。寫一個新的 `Look`，做成 asset，再到 `BlockBreaker.unity` 把它指定給 `Game`。規則、聲音和操作都不用改。現在這個是 `Assets/BlockBreaker/View/Dial/DialLook.cs`。

## 自己跑

需要 Unity 6000.7.1f1 加 Web Build Support、Unity CLI (`winget install Unity.CLI`)、Node.js 22 以上和 Chrome。全部在背景執行，不會跳出視窗。

```sh
node tools/unity-web.mjs check .            # 需要的東西都裝好了嗎
node tools/unity-web.mjs test .             # 規則和畫面的測試
node --test "tools/test/*.test.mjs"         # 工具和素材清單的測試
node tools/unity-web.mjs build . ../web     # 做出網頁版
node tools/play.mjs ../web                  # 用觸控玩完第一關，再讓球掉到結束
node tools/play.mjs ../web --keys           # 換成鍵盤再玩一次
node tools/play.mjs ../web --mouse          # 換成滑鼠再玩一次
node tools/pause.mjs ../web                 # 暫停、離開網頁、轉手機，每個按鈕都按過
```

`../web` 是靜態檔案，放到任何網站的任何子路徑都能玩。網址加 `?lang=en` 會換成英文。

## In English

A 2018 practice game from a Unity course, remade in 2026. The idea is the same: move the paddle, keep the ball in play and break every brick. The art, the sound and the levels are new. The bricks are now rings around a dial, and the first three levels grew out of the three from 2018. It runs in a browser on a phone or a computer. A phone has to be upright, and the game waits and says so when it is not. The button in the corner, Esc or P pauses the game. The rules live in assemblies that cannot reference Unity, and tests show that the ball cannot get stuck between walls. Add `?lang=en` to the address to play in English.

## 致謝 Credits

原作是跟著 GameDev.tv 的 [The Complete Unity Developer](http://gdev.tv/cudgithub) 課程做的。課程的授權聲明在 [CREDITS.md](CREDITS.md)，每個素材的來源和授權在 [ASSETS.md](ASSETS.md)。

The original was made while taking [The Complete Unity Developer](http://gdev.tv/cudgithub) by GameDev.tv. The course's licence notice is in [CREDITS.md](CREDITS.md), and the source and licence of every asset is in [ASSETS.md](ASSETS.md).
