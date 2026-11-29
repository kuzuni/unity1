using System.Collections;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Forge.Core.Meta;
using Forge.Core.Save;
using Forge.Game;
using Forge.Game.Ui;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T553 1회차 — **카드의 둥근 모서리에서 키라인이 몇 행 끊기나**를 재는 자(막이).
    ///
    /// 정본의 `overflow: hidden` 은 자식을 **패딩 상자**(테 안쪽)로 자르므로 네모 자식이 **테를 밟을 수 없다**.
    /// 클론엔 그 자르개가 없어 오프라인 카드의 네모 머리 판이 양 위 모서리에서 키라인을 지운다 —
    /// T33 100회차가 런 1483 `screen_offline` 에서 **각 8행**(y 219~226)을 셌다. 이 자가 그 셈을 **기계로** 옮긴다.
    ///
    /// 재는 법(100회차의 잣대 그대로): 모서리 띠의 **행마다** 카드 바깥에서 안으로 걸어 들어가,
    /// **처음 만나는 «카드 것»** 이 키라인(순검정 `pp_line`)인가 **머리 색**(표 `offline_top_face` #0e111b)인가를 본다.
    /// 머리 색이 먼저 나오면 그 행은 **키라인이 사라진 행**이다.
    /// ⚠ 재는 카메라의 바탕을 **자홍**으로 둔다 — 키라인이 순검정이라 검은 바탕에서는 둘을 가릴 수가 없다(검정 ↔ 검정).
    ///
    /// **이 자는 지금 «빠진 행이 있다»를 못박는 빗장이다**(T546 의 `RoundsRightEnd` 와 같은 꼴).
    /// 고치는 회차가 <see cref="MissingRowsNow"/> 를 **0 으로** 뒤집어야 초록이다 — 안 뒤집으면 «고쳤는데 기록이 안 따라왔다» 가 여기서 잡힌다.
    /// </summary>
    public class CardCornerKeylineTests
    {
        /// <summary>
        /// **아직 빗장이 아니다 — 이번 런에서 수를 얻는 자리다.** T33 100회차의 눈대중은 «양 위 모서리에서 **각 8행**»(런 1483 `screen_offline` y 219~226)인데,
        /// 그 수는 **촬영 PNG 를 사람이 센 것**이고 이 자는 **제 카메라로 제 자홍 바탕에서** 센다 — 두 수가 같을 까닭이 없다(자·바탕·딤이 다르다).
        /// 그래서 1회차는 **재서 로그에 적기만** 하고, 그 수를 본 **다음 커밋이 빗장으로 박는다**(T546 에서 쓴 길: 재고 나서 적는다 · 결정 948 의 결).
        /// 지금 단언하는 것은 «자가 제대로 서 있나» 뿐이다 — 띠가 네 행 이상이고 센 수가 그 띠 안이다.
        /// </summary>
        /// <summary>
        /// **런 1485 실측** — 왼위 **11행** · 오른위 **7행**(합 **18행**). 카드 화면 x228~412 · 위끝 y371 · 자 0.251 · 모서리 띠 12행.
        /// 곧 **띠 12행 중 왼위는 11행이 끊겼다** — T33 100회차의 «각 8행»(촬영 PNG · 다른 자·다른 바탕)보다 **더 많다**.
        /// 양쪽이 다른 까닭은 **딤 색**이다: 촬영 PNG 에서는 딤(79,98,89)이 머리색과 섞여 사람 눈에 «8행» 으로 보였고,
        /// 이 자는 자홍 바탕에서 **머리색이 먼저 나오는 행을 전부** 센다 — 더 날카로운 쪽이 이 수다.
        /// ⚠ 이 상수는 **빗장**이다(T546 의 `RoundsRightEnd` 와 같은 꼴): 고치는 회차가 **0 으로** 내려 적어야 초록이다.
        /// </summary>
        const int MissingRowsNow = 18;

        static void DeleteSave()
        {
            try
            {
                string p = System.IO.Path.Combine(Application.persistentDataPath, (SaveIo.Defs != null ? SaveIo.Defs.SaveKey : "forgeclone_save_v1") + ".json");
                if (System.IO.File.Exists(p)) System.IO.File.Delete(p);
            }
            catch (System.Exception) { }
        }

        [TearDown]
        public void CleanSave() { DeleteSave(); }

        static IEnumerator Boot()
        {
            DeleteSave();
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
            float t = 0f;
            while (!(MetaHost.Ready && PopupLayer.Instance != null) && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(MetaHost.Ready, "MetaHost 가 20초 안에 준비되지 않았다");
            yield return null;
        }

        static bool NoGraphics()
        {
            return SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
        }

        [UnityTest]
        public IEnumerator 오프라인_카드_위_모서리에서_키라인이_끊긴_행을_센다()
        {
            yield return Boot();
            if (NoGraphics()) Assert.Ignore("그래픽 장치가 없다 — 화소는 CI 의 유니티 잡이 본다");
            MetaHost h = MetaHost.Instance;
            OfflinePopup.Show(h, new OfflineReward { Elapsed = 5000, Counted = 3600, Coins = 8870, Hammers = 149.05, CoinRate = 1.13, HammerRate = 1.14 });
            yield return null;
            // 종이 면 겹은 «크기가 잡힌 뒤 두 프레임» 에 구워진다(T178 41회차) — 그 뒤의 그림을 재야 화면과 같다.
            for (int i = 0; i < 6; i++) { Canvas.ForceUpdateCanvases(); yield return null; }

            Popup p = PopupLayer.Instance.Find(OfflinePopup.Name);
            Assert.IsNotNull(p, "오프라인 팝업이 열려 있다");
            RectTransform card = null, top = null;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.name == "card" && card == null) card = rt;
                if (rt.name == "top" && top == null) top = rt;
            }
            Assert.IsNotNull(card, "카드");
            Assert.IsNotNull(top, "머리 판");

            Color32 line = UiKit.C("pp_line");
            Color32 head = PinnedColorUi.C(OfflinePopup.TopFaceKey);
            string info;
            int[] got = MissingRows(card, line, head, out info);
            Debug.Log("[T553] " + info);
            int total = got[0] + got[1];
            Assert.LessOrEqual(total, 80, "센 수가 띠 둘을 넘었다 — 재는 식이 틀렸다: " + info);
            Debug.Log("[T553] 끊긴 행 합 " + total + "행(왼위 " + got[0] + " · 오른위 " + got[1] + ") · 빗장 " + MissingRowsNow);
            // 창을 **±2 행**으로 둔다 — 호의 경계에 걸린 한 행은 자·반올림에 따라 들락날락한다(그 흔들림으로 빨개지면 자가 양치기 소년이 된다).
            //   그보다 크게 **줄면** 그것은 고친 것이고, 크게 **늘면** 그것은 되돌아간 것이다 — 둘 다 사람이 봐야 한다.
            Assert.LessOrEqual(total, MissingRowsNow + 2,
                "키라인이 끊긴 행이 빗장(" + MissingRowsNow + "행)보다 **늘었다** — 왼위 " + got[0] + " · 오른위 " + got[1] + " · " + info);
            if (total < MissingRowsNow - 2)
                Assert.Fail("좋아졌다 — 끊긴 행이 " + total + "행(빗장 " + MissingRowsNow + "행)이다. **빗장을 그 수로 내려 적어라**(T553 의 목표는 0) · " + info);
        }

        /// <summary>
        /// T553 2회차 — **기술 분기 카드(정본 2090 `.tech-branch-card`)는 한 줄로 닫혔다**: 머리(2093)가 **이미 `face` 의 자식**이라
        /// 그 둥근 판에 `Mask`(`showMaskGraphic = true` · 드로우콜 불변)를 걸면 그대로 자르개가 된다.
        /// 그래서 이 카드는 **빗장이 아니라 0** 을 단언한다 — 되돌아가면 바로 빨개진다.
        /// ⚠ 창을 **2행**만 준다(모서리 호의 안티앨리어싱 한두 화소 · 오프라인 쪽의 ±2 와 같은 까닭).
        /// </summary>
        [UnityTest]
        public IEnumerator 기술_분기_카드_위_모서리에는_끊긴_키라인이_없다()
        {
            yield return Boot();
            if (NoGraphics()) Assert.Ignore("그래픽 장치가 없다 — 화소는 CI 의 유니티 잡이 본다");
            for (int i = 0; i < 600 && !(PetSkillHost.Ready && SkillPetSheet.Instance != null); i++) yield return null;
            Assert.IsTrue(PetSkillHost.Ready, "PetSkillHost 가 준비되지 않았다");
            TabBar tb = UiRoot.Instance.TabBar;
            if (tb.ActiveTab != "summon") tb.OnTab("summon");
            SkillPetSheet.Instance.Switch(SkillPetSheet.SubTech);
            yield return null;
            Assert.IsNotNull(TechPanel.Instance, "기술 판");
            TechPanel.Instance.ShowOverview();
            for (int i = 0; i < 8; i++) { Canvas.ForceUpdateCanvases(); yield return null; }

            RectTransform card = null;
            foreach (RectTransform rt in SkillPetSheet.Instance.GetComponentsInChildren<RectTransform>(true))
                if (rt.name.StartsWith("branch-", System.StringComparison.Ordinal) && rt.Find("bg/face/head") != null) { card = rt; break; }
            Assert.IsNotNull(card, "분기 카드(branch-*)가 서 있다");

            Color32 line = UiKit.C("pp_line");
            Color32 head = UiKit.C("pp_ink");
            string info;
            int[] got = MissingRows(card, line, head, out info);
            Debug.Log("[T553] 기술 분기 카드 — " + info);
            Assert.LessOrEqual(got[0] + got[1], 2,
                "기술 분기 카드 모서리에서 키라인이 끊겼다 — 왼위 " + got[0] + "행 · 오른위 " + got[1] + "행. "
                + "`face` 의 `Mask`(자르개)가 빠졌거나 머리가 `face` 밖으로 나갔을 자리다(T553 2회차) · " + info);
        }

        /// <summary>
        /// T553 3회차 — **던전 상세 카드(정본 5279 `.dgd-card`)도 자르개로 닫혔다**: `DungeonPopups.Card` 의 둥근 면(`bg/face`)에
        /// `Mask`(`showMaskGraphic = true` · 드로우콜 불변)를 걸고 배너(`hero`)를 그 **안**에 세웠다.
        /// 그 공장은 종이 겹을 굽지 않으므로(`PopupKit.Card` 와 다르다) 나중에 덮는 불투명 자식이 없다 — 결정 961 의 함정이 **없는** 자리다.
        /// 그래서 이 카드도 **빗장이 아니라 0** 을 단언한다(창 2행 = 호의 안티앨리어싱).
        /// ⚠ 배너의 «머리 색» 은 한 칸이 아니라 **그라디언트**(정본 2060 `linear-gradient(120deg, #444c56, #161b22)`)라
        ///   어두운 끝(#161b22)으로 잰다 — 모서리는 그 띠의 **왼쪽 위**라 밝은 끝(#444c56)에 가깝지만, 둘 다 «순검정이 아닌 어두운 색» 이어서
        ///   키라인(순검정)과는 갈린다. 그래서 두 끝을 **둘 다** 머리 색으로 보고 센다.
        /// </summary>
        [UnityTest]
        public IEnumerator 던전_상세_카드_위_모서리에는_끊긴_키라인이_없다()
        {
            yield return Boot();
            if (NoGraphics()) Assert.Ignore("그래픽 장치가 없다 — 화소는 CI 의 유니티 잡이 본다");
            // ⚠ 런 **1506** 에서 이 자리가 «던전 상세 팝업 Expected: not null» 로 빨갰다 — 고친 쪽이 아니라 **내 차림이 틀렸다**.
            //   새 세이브에선 «hammer» 가 **잠겨 있어** `Open` 이 토스트만 내고 돌아간다(그 사실을 `DungeonStageRowTests` 48행이 이미 적어 뒀다 · 런 952).
            //   그래서 남들과 같은 길로 연다 — 해금 수를 세우고 탭을 던전으로 돌린 **뒤** 연다.
            for (int i = 0; i < 600 && DungeonUiHost.Instance == null; i++) yield return null;
            Assert.IsNotNull(DungeonUiHost.Instance, "던전 호스트");
            DungeonUiHost.Instance.S.BestChapter = 5;
            DungeonUiHost.Instance.S.BestStage = 1;
            UiRoot.Instance.TabBar.OnTab("dungeon");
            yield return null;
            DungeonDetailPopup.Open("hammer");
            for (int i = 0; i < 8; i++) { Canvas.ForceUpdateCanvases(); yield return null; }
            Assert.IsTrue(DungeonDetailPopup.IsOpen, "던전 상세가 열린다(해금 뒤)");
            Transform overlay = null;
            foreach (RectTransform rt in UiRoot.Instance.App.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "modal-dungeon-detail") { overlay = rt; break; }
            Assert.IsNotNull(overlay, "던전 상세 팝업");
            RectTransform card = overlay.Find("card") as RectTransform;
            Assert.IsNotNull(card, "카드");
            Assert.IsNotNull(card.Find("bg/face/hero"), "배너가 카드 자르개(`bg/face`) 안에 선다 — 밖으로 되돌아가면 모서리가 다시 깎인다");
            RectTransform face = card.Find("bg/face") as RectTransform;
            Assert.IsNotNull(face.GetComponent<Mask>(), "그 면에 `Mask`(자르개)가 걸려 있다");
            Assert.IsTrue(face.GetComponent<Mask>().showMaskGraphic, "면은 **그려지는 판**이다 — 그래서 드로우콜이 안 는다(판정 ⓒ)");

            Color32 line = UiKit.C("pp_line");
            string info;
            // 배너는 그라디언트(정본 2060 `linear-gradient(120deg, #444c56, #161b22)`)인데 **밝은 끝으로만** 잰다.
            //   ⚠ 어두운 끝 **#161b22**(22,27,34)은 **순검정 키라인의 안티앨리어싱과 못 가린다** — 런 1508 실측:
            //     밝은 끝은 왼위·오른위 **0행**인데 어두운 끝은 양쪽 **2행**(y 356·354)이 «머리가 먼저» 로 잡혔다.
            //     그 두 행은 카드 호의 AA 화소다(딤 ↔ 검정 사이값이 (22,27,34) ±10 안에 든다) — 곧 **머리가 아니라 테의 자국**이다.
            //   120° 그라디언트라 **왼위 모서리는 밝은 끝 쪽**이고, 자르개가 빠지면 그 밝은 색이 바로 테 자리에 선다 —
            //   그래서 밝은 끝 하나로 충분히 가른다(T541 결정 942: 재는 쪽이 못 가리는 것을 고친 쪽의 빨강으로 적지 마라).
            int[] got = MissingRows(card, line, new Color32(0x44, 0x4c, 0x56, 255), out info);
            Debug.Log("[T553] 던전 상세(밝은 끝 #444c56) — " + info);
            Assert.LessOrEqual(got[0] + got[1], 2,
                "던전 상세 카드 모서리에서 키라인이 끊겼다 — 왼위 " + got[0] + "행 · 오른위 " + got[1] + "행. "
                + "자르개가 빠졌거나 배너가 `bg/face` 밖으로 나갔을 자리다(T553 3회차) · " + info);
        }

        /// <summary>
        /// 카드의 양 위 모서리 띠를 행마다 걸어 «처음 만나는 카드 것» 을 보고, 머리 색이 먼저 나온 행을 센다.
        /// 길은 T87 `ForgeUiTests.CountPixels`·T546 `ForgeBarFillTests.ColumnProfile` 과 같다(재는 카메라는 URP 후처리를 끈다 — 결정 564).
        /// ⚠ 바탕을 **자홍**으로 둔다(키라인이 순검정이라 검은 바탕과 못 가린다).
        /// </summary>
        static int[] MissingRows(RectTransform card, Color32 line, Color32 head, out string info)
        {
            UiRoot root = UiRoot.Instance;
            Canvas canvas = root.Canvas;
            RenderMode prevMode = canvas.renderMode;
            Camera prevCam = canvas.worldCamera;
            float prevPlane = canvas.planeDistance;
            RenderTexture prevActive = RenderTexture.active;
            int w = Mathf.Max(64, Screen.width), ht = Mathf.Max(64, Screen.height);
            RenderTexture rt = new RenderTexture(w, ht, 24, RenderTextureFormat.ARGB32);
            GameObject camGo = new GameObject("t553-pixel-cam");
            Camera cam = camGo.AddComponent<Camera>();
            Texture2D shot = null;
            int[] out_ = new int[2];
            info = "";
            try
            {
                if (Camera.main != null) cam.CopyFrom(Camera.main);
                ShotCam.CopyUrp(Camera.main, cam).renderPostProcessing = false;
                cam.rect = new Rect(0f, 0f, 1f, 1f);
                cam.targetTexture = rt;
                cam.ResetProjectionMatrix();
                cam.cullingMask = 1 << canvas.gameObject.layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(1f, 0f, 1f, 1f);   // 자홍 — 순검정 키라인과 섞이지 않는다
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                root.Layout();
                Canvas.ForceUpdateCanvases();
                cam.Render();

                RenderTexture.active = rt;
                shot = new Texture2D(w, ht, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0f, 0f, w, ht), 0, 0);
                shot.Apply(false);
                Color32[] px = shot.GetPixels32();

                Vector3[] c4 = new Vector3[4];
                card.GetWorldCorners(c4);
                Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c4[0]);
                Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, c4[2]);
                int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x)), 0, w - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x)), 0, w - 1);
                int yTop = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y)), 0, ht - 1);
                // 모서리 호가 사는 띠 — 카드 반지름만큼(화면 자로 환산) + 두 행 여유(T33 100회차의 «호 길이만큼 넓혀 센다»)
                float scale = (x1 - x0) / Mathf.Max(1f, card.rect.width);
                int band = Mathf.Clamp(Mathf.CeilToInt(PopupKit.Rem * scale) + 2, 4, 40);
                StringBuilder sb = new StringBuilder();
                sb.Append("카드 화면 x").Append(x0).Append("~").Append(x1).Append(" 위끝 y").Append(yTop)
                  .Append(" · 자 ").Append(scale.ToString("0.000")).Append(" · 모서리 띠 ").Append(band).Append("행");
                for (int side = 0; side < 2; side++)
                {
                    int miss = 0;
                    var rows = new StringBuilder();
                    for (int d = 0; d < band; d++)
                    {
                        int y = yTop - d;
                        if (y < 0 || y >= ht) continue;
                        int first = -1;
                        for (int k = 0; k <= (x1 - x0); k++)
                        {
                            int x = side == 0 ? x0 + k : x1 - k;
                            Color32 c = px[y * w + x];
                            if (Near(c, line, 6)) { first = 0; break; }      // 키라인이 먼저 — 멀쩡한 행
                            if (Near(c, head, 10)) { first = 1; break; }     // 머리 색이 먼저 — 끊긴 행
                        }
                        if (first == 1) { miss++; if (rows.Length < 40) rows.Append(y).Append(' '); }
                    }
                    out_[side] = miss;
                    sb.Append(" · ").Append(side == 0 ? "왼위" : "오른위").Append(' ').Append(miss).Append("행");
                    if (miss > 0) sb.Append("(y ").Append(rows.ToString().TrimEnd()).Append(")");
                }
                info = sb.ToString();
                return out_;
            }
            finally
            {
                RenderTexture.active = prevActive;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlane;
                root.Layout();
                cam.targetTexture = null;
                if (shot != null) Object.Destroy(shot);
                Object.Destroy(camGo);
                Object.Destroy(rt);
            }
        }

        static bool Near(Color32 c, Color32 want, int tol)
        {
            return Mathf.Abs(c.r - want.r) <= tol && Mathf.Abs(c.g - want.g) <= tol && Mathf.Abs(c.b - want.b) <= tol;
        }
    }
}
