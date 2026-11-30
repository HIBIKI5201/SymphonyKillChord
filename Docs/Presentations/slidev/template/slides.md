---
theme: "default"
title: "__TITLE__"
info: "__SUBTITLE__"
colorSchema: "dark"
aspectRatio: "16/9"
canvasWidth: 1280
fonts: {"provider": "none"}
layout: "raw"
transition: "fade"
routerMode: "hash"
exportFilename: "__EXPORT_NAME__"
drawings: {"enabled": false}
highlighter: "shiki"
---

<Stage no-foot accent="#e6283c">
  <img src="/img/key_visual.jpg" class="kv" alt="Symphony Kill Chord のキービジュアル">
  <div class="kv-shade" />
  <div class="cover">
    <div class="chip up"><i />__EVENT__</div>
    <h1 class="cover-t up d1">__TITLE__</h1>
    <div class="cover-s up d2">__SUBTITLE__</div>
    <div class="cover-p up d3">__SPEAKER__</div>
  </div>
</Stage>

<!--
【0:00〜0:25】こんにちは、__SPEAKER__です。今日は「__TITLE__」をテーマに、要点と具体例をお話しします。
-->

---
layout: "section"
section: "導入"
accent: "#3ec8f0"
no: "01"
head: "作品と発表のゴール"
sub: "Symphony Kill Chord の概要と今日の目次"
transition: "fade"
---

<!--
【0:25〜0:30】まずは作品の概要と、今日の全体像から確認します。
-->

---
layout: "raw"
transition: "slide-left"
---

<Stage section="導入" accent="#3ec8f0">
  <div class="inner">
    <div class="chip up"><i />導入</div>
    <h1 class="t up d1">音楽が、ゲームのルールそのもの</h1>
    <div class="game">
      <div class="game-l">
        <div class="theme up d1">Symphony Kill Chord</div>
        <div class="genre up d2">リズムアクション <span>×</span> TPS</div>
        <div class="catch up d2">独自のビートで爽快バトル</div>
        <div class="pts">
          <div class="pt up d3" style="--c: var(--green)">音楽の拍に合わせて攻撃・回避</div>
          <div class="pt up d3" style="--c: var(--yellow)">撃つリズムで武器とスキルが変わる</div>
          <div class="pt up d4" style="--c: var(--red)">ここに発表文脈に合わせた実績・特徴を1行</div>
        </div>
      </div>
      <div class="card up d2 game-v">
        <!-- 動画を使う場合は下の img を <video src="/video/gameplay.mp4" poster="/video/gameplay_poster.jpg" autoplay muted loop playsinline /> に差し替え -->
        <img src="/img/key_visual.jpg" alt="プレイ画面またはキービジュアル">
      </div>
    </div>
  </div>
</Stage>

<!--
【0:30〜1:05】Symphony Kill Chord は、音楽の拍に合わせて戦う3Dのリズムアクションゲームです。譜面ではなく、プレイヤーが撃つリズムによって武器やスキルが切り替わります。右の画面を実機プレイ動画に差し替えると、冒頭30秒で世界観が一気に伝わります。
-->

---
layout: "raw"
transition: "slide-left"
---

<Stage section="導入" accent="#3ec8f0">
  <div class="inner">
    <div class="chip up"><i />導入</div>
    <h1 class="t up d1">数字で見る規模と、今日の4つの柱</h1>
    <div class="stats">
      <div class="stat up d1" style="--c: var(--cyan)"><b>57<small>人</small></b><span>見出しラベル 1</span><p>補足テキスト（職種・内訳など）</p></div>
      <div class="stat up d2" style="--c: var(--green)"><b>25<small>人</small></b><span>見出しラベル 2</span><p>補足テキスト（割合・特徴など）</p></div>
      <div class="stat up d3" style="--c: var(--red)"><b>1<small>年間</small></b><span>見出しラベル 3</span><p>補足テキスト（期間・実績など）</p></div>
    </div>
    <div class="agenda-bar up d4">
      <div class="ag" style="--c: var(--orange)"><i>1</i>柱 1 のテーマ</div>
      <div class="ag" style="--c: var(--green)"><i>2</i>柱 2 のテーマ</div>
      <div class="ag" style="--c: var(--blue)"><i>3</i>柱 3 のテーマ</div>
      <div class="ag" style="--c: var(--purple)"><i>4</i>柱 4 のテーマ</div>
    </div>
  </div>
</Stage>

<!--
【1:05〜1:40】数字カードは最大3つ、アジェンダは3〜4柱に絞るのが見やすさのコツです。聞き手が全体の見取り図を持てるように、ここで今日の話す順番を示します。
-->

---
layout: "section"
section: "本題"
accent: "#ff8a1f"
no: "02"
head: "やったことと実例"
sub: "概念図解 → 具体例の2ステップで伝える"
transition: "fade"
---

<!--
【1:40〜1:45】ここから本題に入ります。図解と実例のセットで紹介します。
-->

---
layout: "raw"
transition: "slide-left"
---

<Stage section="本題" accent="#ff8a1f">
  <div class="inner">
    <div class="chip up"><i />本題 ／ ルール</div>
    <h1 class="t up d1">3つの約束カード（大きな数字＋見出し＋説明）</h1>
    <div class="rules">
      <div class="rule up d1" style="--c: var(--orange)">
        <div class="num">01</div>
        <b>約束・原則タイトル 1</b>
        <span>2〜3行で具体的にどう運用しているかを簡潔に書く。</span>
      </div>
      <div class="rule up d2" style="--c: var(--cyan)">
        <div class="num">02</div>
        <b>約束・原則タイトル 2</b>
        <span>抽象論ではなく「時間・頻度・数値」を入れると伝わる。</span>
      </div>
      <div class="rule up d3" style="--c: var(--green)">
        <div class="num">03</div>
        <b>約束・原則タイトル 3</b>
        <span>聞き手が自分の現場に持ち帰れる表現で締める。</span>
      </div>
    </div>
    <div class="rule-foot up d4">
      <div class="take">下の要点ピルで1スライドの結論を1行にまとめる</div>
    </div>
  </div>
</Stage>

<!--
【1:45〜2:25】3つの約束レイアウトは、チームルールや設計原則を3本柱で語るときに最適です。各カードは「数字またはキーワード」「太字タイトル」「2〜3行の説明」に揃えます。
-->

---
layout: "raw"
transition: "slide-left"
---

<Stage section="本題" accent="#3ddc84">
  <div class="inner">
    <div class="chip up"><i />本題 ／ 実例</div>
    <h1 class="t up d1">実例カード（2列・3列・2×2 の切り替えが可能）</h1>
    <div class="cases c3">
      <div class="case up d1" style="--c: var(--cyan)">
        <span class="tag">実例 01</span>
        <h2>ツール・仕組み名 A</h2>
        <p class="lead">何を解決するために導入したかを1〜2行で示す。</p>
        <ul>
          <li>具体的な運用ポイント 1</li>
          <li>得られた効果や数値 2</li>
        </ul>
      </div>
      <div class="case up d2" style="--c: var(--green)">
        <span class="tag">実例 02</span>
        <h2>ツール・仕組み名 B</h2>
        <p class="lead">クラスを c2 / c3 / c4 に変えるだけで列数を調整できる。</p>
        <ul>
          <li>具体的な運用ポイント 1</li>
          <li>得られた効果や数値 2</li>
        </ul>
      </div>
      <div class="case up d3" style="--c: var(--red)">
        <span class="tag">実例 03</span>
        <h2>ツール・仕組み名 C</h2>
        <p class="lead">固有名詞と実数値を出すと説得力が一気に上がる。</p>
        <ul>
          <li>具体的な運用ポイント 1</li>
          <li>得られた効果や数値 2</li>
        </ul>
      </div>
    </div>
  </div>
</Stage>

<!--
【2:25〜3:05】図解で仕組みを説明した直後に、この実例カードで具体的なツール名や施策名を出します。概念と実例をセットにすることで、再現性のある発表になります。
-->

---
layout: "raw"
transition: "slide-left"
---

<Stage section="本題" accent="#3ddc84">
  <div class="inner">
    <div class="chip up"><i />本題 ／ 実画面</div>
    <h1 class="t up d1">実画面スクショ＋右解説（shot-split）</h1>
    <div class="shot-split">
      <div class="shot-card up d1">
        <div class="shot-img">
          <img src="/img/key_visual.jpg" alt="ここにツールやゲーム画面のスクリーンショットを配置">
        </div>
        <div class="shot-cap">
          <b>画面タイトル（例：KillChord Conductor）</b>
          <span>補足キャプション</span>
        </div>
      </div>
      <div class="shot-side">
        <div class="case up d2" style="--c: var(--green)">
          <span class="tag">ポイント 01</span>
          <h2>画面で見せたい価値 1</h2>
          <ul>
            <li>操作や視覚情報のどこに注目してほしいか</li>
            <li>導入前と比べて何が楽になったか</li>
          </ul>
        </div>
        <div class="case up d3" style="--c: var(--cyan)">
          <span class="tag">ポイント 02</span>
          <h2>画面で見せたい価値 2</h2>
          <ul>
            <li>定量的な成果やチームの反応</li>
            <li>今後の展開や応用先</li>
          </ul>
        </div>
      </div>
    </div>
  </div>
</Stage>

<!--
【3:05〜3:45】自作ツールやゲームのUIを見せるときは、左に大きくスクリーンショット、右に2枚の解説カードを置く shot-split レイアウトを使います。
-->

---
layout: "raw"
transition: "slide-left"
---

<Stage section="実践" accent="#a65cff">
  <div class="inner">
    <div class="chip up"><i />実践 ／ タイムライン</div>
    <h1 class="t up d1">マイルストーン・進行の振り返り（6カード）</h1>
    <div class="mile">
      <div class="mc up d1" style="--c: var(--cyan)"><div class="when">2025.10</div><b>フェーズ 1</b><span>企画立ち上げ・コア検証</span></div>
      <div class="mc up d1" style="--c: var(--orange)"><div class="when">2025.12</div><b>フェーズ 2</b><span>プロトタイプ完成・試遊</span></div>
      <div class="mc up d2" style="--c: var(--green)"><div class="when">2026.03</div><b>フェーズ 3</b><span>アルファ版・基盤自動化</span></div>
      <div class="mc up d2" style="--c: var(--blue)"><div class="when">2026.06</div><b>フェーズ 4</b><span>ベータ版・審査会通過</span></div>
      <div class="mc up d3" style="--c: var(--purple)"><div class="when">2026.08</div><b>フェーズ 5</b><span>展示ビルド・運営リハーサル</span></div>
      <div class="mc up d3" style="--c: var(--red)"><div class="when">2026.09</div><b>本番出展</b><span>目標達成と振り返り</span></div>
    </div>
  </div>
</Stage>

<!--
【3:45〜4:20】1年間の歩みやロードマップを語るときは、6枚のマイルストーンカードを使います。時期・フェーズ名・やったことの3要素に絞ると視線が迷いません。
-->

---
layout: "raw"
transition: "fade"
---

<Stage section="まとめ" accent="#e6283c">
  <div class="inner">
    <div class="chip up"><i />まとめ</div>
    <h1 class="t up d1">持ち帰ってほしい3つの鍵</h1>
    <div class="sum">
      <div class="sc up d1" style="--c: var(--orange)"><i>1</i><b>鍵 1 のタイトル</b><span>聞き手が覚えるべき1行メッセージ</span></div>
      <div class="sc up d2" style="--c: var(--green)"><i>2</i><b>鍵 2 のタイトル</b><span>聞き手が覚えるべき1行メッセージ</span></div>
      <div class="sc up d3" style="--c: var(--purple)"><i>3</i><b>鍵 3 のタイトル</b><span>聞き手が覚えるべき1行メッセージ</span></div>
    </div>
    <div class="thanks up d4">
      ご清聴ありがとうございました
      <small>__SPEAKER__ ／ Symphony Kill Chord</small>
    </div>
  </div>
</Stage>

<!--
【4:20〜5:00】最後に、今日持ち帰ってほしい3つの鍵を振り返ります。ご清聴ありがとうございました。
-->
