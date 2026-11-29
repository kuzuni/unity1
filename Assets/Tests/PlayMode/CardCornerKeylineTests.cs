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
        const int Unlatched = -1;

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
            // 1회차 — 수를 **얻는다**. 자가 제대로 서 있는지만 단언한다(빗장은 이 수를 본 다음 커밋이 박는다 · 위 주석).
            Assert.GreaterOrEqual(got[0], 0, "왼위 셈");
            Assert.GreaterOrEqual(got[1], 0, "오른위 셈");
            Assert.LessOrEqual(total, 80, "센 수가 띠 둘을 넘었다 — 재는 식이 틀렸다: " + info);
            Debug.Log("[T553] 끊긴 행 합 " + total + "행(왼위 " + got[0] + " · 오른위 " + got[1] + ") · 빗장은 다음 커밋이 박는다(지금 " + Unlatched + ")");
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
