using System.Collections;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Forge.Core.Data;
using Forge.Core.Save;
using Forge.Game;
using Forge.Game.Ui;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T546 1회차 — **부분 채움을 세워 오른끝 단면을 재는 자**.
    ///
    /// T33 96회차가 진행바의 차이를 한 줄로 좁혀 놨다: 정본은 **네모 채움을 둥근 트랙으로 자르고**(왼끝만 둥글다) 클론은
    /// **채움 자체를 `Sliced` 둥근 그림으로 굽는다**(양끝 둥글다) — 곧 **부분 채움에서만** 갈린다. 그런데 97회차가 런 1461 의
    /// 촬영 73장을 전수로 훑어 **부분 채움이 한 자리도 없다**는 것을 봤다. 그래서 «갈리는 자리» 를 아무도 못 본다.
    ///
    /// 까닭은 이 회차가 수로 집었다 — 촬영 세이브는 `UiShotsTests` 가 `ForgeLevel = 29` 로 세우고 남은 시간을 **96분**으로 박는데,
    /// 레벨 29 → 30 의 업그레이드 시간은 표(`balance.json` `forgeUpgrades.30.time`)로 **1,584,000초(440시간)** 다. 곧
    /// 채움 비 = 1 − 5760 ÷ 1584000 = **0.9964** — 트랙 폭의 99.6%다. 둥근 오른끝이 트랙의 둥근 오른끝과 거의 겹쳐
    /// **네모든 둥글든 같은 그림**이 된다(등재문이 «100%» 로 적은 것이 이 수다). 아래 첫 자가 그 수를 못박는다.
    ///
    /// 그래서 등재문 ⓐ 의 두 길 중 «**새 진단 샷**이 안전하다» 쪽을 골랐다 — `UiShotsTests` 의 `UpgradeEndsAt` 은
    /// **공용 세이브**라 그 수를 건드리면 `forge-info`·`autoforge` 두 샷이 같이 움직이고 `GearSignature` 꼴 서명도 흔들린다.
    /// 이 자는 제 세이브(부팅 때 지운 새 세이브 · 레벨 1)에서 **제 팝업**을 열어 제 샷 한 장(`screen_t546-upgbar`)만 굽는다.
    /// ⚠ `h.Push()` 를 부르지 않는다 — 세이브 파일에 쓸 일이 없다(지우고 들어와 지우고 나간다).
    ///
    /// **재는 것**: 채움 오른끝의 **세로 단면**. 네모면 오른쪽 끝 열도 채움 높이 그대로고, 둥글면 마지막 몇 열에서 줄어든다.
    /// 두 가설(네모 · 둥글다)의 예측을 **같이** 세워 어느 쪽이 더 맞는지로 적는다 — «줄어들었다» 한쪽만 재면 흐린 그림을
    /// 둥글다고 읽기 쉽다(T541 결정 942: 재는 쪽이 틀리면 고친 쪽이 억울하게 빨개진다).
    /// </summary>
    public class ForgeBarFillTests
    {
        /// <summary>겨눈 채움 비 — 등재문 판정의 20~80% 안이고, 가운데에 찍히는 남은시간 글자(`upg-time`)보다 오른끝이 오른쪽에 오게 민 자리.</summary>
        const double TargetFrac = 0.62;

        /// <summary>
        /// **이번 실측의 답** — 클론 채움은 오른끝도 **둥글다**(정본은 네모 · T33 96회차).
        /// 고치는 작업(채움을 네모로 굽고 트랙으로 자르기)이 이 상수를 `false` 로 뒤집어야 한다 — 안 뒤집으면 아래 자가 빨개져
        /// «고쳤는데 기록이 안 따라왔다» 를 그 자리에서 잡는다. 곧 이 줄은 **기록이 아니라 빗장**이다.
        /// </summary>
        const bool CloneRoundsRightEnd = true;

        private static IEnumerator Boot()
        {
            try { if (System.IO.File.Exists(SaveIo.SavePath)) System.IO.File.Delete(SaveIo.SavePath); } catch (System.Exception) { }
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
            float t = 0f;
            while (!(ForgeHost.Ready && MetaHost.Ready && PopupLayer.Instance != null) && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(ForgeHost.Ready, "ForgeHost 가 20초 안에 준비되지 않았다");
            yield return null;
        }

        [TearDown]
        public void CleanSave()
        {
            try { if (System.IO.File.Exists(SaveIo.SavePath)) System.IO.File.Delete(SaveIo.SavePath); } catch (System.Exception) { }
        }

        static bool NoGraphics()
        {
            return SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
        }

        static RectTransform Named(Transform root, string name)
        {
            foreach (RectTransform rt in root.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == name) return rt;
            return null;
        }

        /// <summary>겨눈 채움 비가 나오게 `UpgradeEndsAt` 을 세우고 확률 정보 팝업을 연다 — 수는 표에서 끌어온다(96분 같은 리터럴을 안 박는다).</summary>
        static IEnumerator OpenWithFrac(ForgeHost h, double frac)
        {
            ForgeUpgrade info = h.UpgradeInfo();
            Assert.IsNotNull(info, "새 세이브(레벨 1)에는 다음 업그레이드가 있어야 한다 — 없으면 진행바 자체가 안 선다");
            double total = h.Engine.UpgradeTime(info);
            Assert.Greater(total, 1.0, "업그레이드 시간(초)");
            h.Forge.UpgradeEndsAt = h.Meta.NowMs + total * (1.0 - frac) * 1000.0;
            Assert.IsTrue(h.Upgrading, "진행 중이어야 진행바가 그려진다");
            ForgeInfoPopup.Open(h);
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
        }

        /// <summary>
        /// ⓐ 촬영 73장에 부분 채움이 없던 **까닭**을 수로 못박고, ⓑ 이 자가 세우는 채움은 판정의 20~80% 안이라는 것을 잰다.
        /// 그래픽 장치가 없어도 도는 자다(상자 수만 본다).
        /// </summary>
        [UnityTest]
        public IEnumerator 촬영_세이브는_996퍼센트_라서_부분_채움이_아니고_이_자는_20에서_80_사이로_세운다()
        {
            yield return Boot();
            ForgeHost h = ForgeHost.Instance;

            // ⓐ 촬영 세이브의 수 — `UiShotsTests` 가 박는 레벨 29 와 96분.
            //    표에서 끌어와 셈만 여기서 한다(그 자의 리터럴을 베껴 쓰지 않는다: 그 자가 수를 바꾸면 이 줄이 따라 움직여야 맞다).
            ForgeUpgrade shot = h.Data.Balance.Forge.Upgrade(30);
            Assert.IsNotNull(shot, "레벨 29 → 30 업그레이드 표");
            double shotFrac = 1.0 - (96.0 * 60.0) / h.Engine.UpgradeTime(shot);
            Debug.Log("[T546] 촬영 세이브: 레벨 29→30 업그레이드 " + h.Engine.UpgradeTime(shot).ToString("0") + "초("
                      + (h.Engine.UpgradeTime(shot) / 3600.0).ToString("0.0") + "시간) · 남은 96분 → 채움 " + (shotFrac * 100.0).ToString("0.00") + "%");
            Assert.Greater(shotFrac, 0.95, "촬영 샷의 채움은 거의 꽉 찬 자리다 — T33 97회차가 73장에서 부분 채움을 못 찾은 까닭이 이것이다");
            Assert.Less(shotFrac, 1.0, "그래도 100%는 아니다(등재문의 «100%» 는 99.64%의 어림이다)");

            // ⓑ 이 자가 세우는 채움 — 트랙 폭의 20~80%.
            yield return OpenWithFrac(h, TargetFrac);
            Popup p = h.Meta.Popups.Find(ForgeInfoPopup.Name);
            Assert.IsNotNull(p, "확률 정보 팝업이 열려 있다");
            RectTransform prog = Named(p.Root, "fi-prog");
            Assert.IsNotNull(prog, "진행바 칸(fi-prog) — 업그레이드 진행 중에만 선다");
            RectTransform track = Named(prog, "track");
            RectTransform fill = Named(prog, "upg-fill");
            Assert.IsNotNull(track, "트랙(track)");
            Assert.IsNotNull(fill, "채움(upg-fill)");
            float ratio = fill.rect.width / track.rect.width;
            Debug.Log("[T546] 채움 상자 " + fill.rect.width.ToString("0.0") + "px ÷ 트랙 " + track.rect.width.ToString("0.0")
                      + "px = " + (ratio * 100.0f).ToString("0.0") + "% · 트랙 높이 " + track.rect.height.ToString("0.0") + "px");
            Assert.Greater(ratio, 0.20f, "부분 채움이어야 한다(판정: 트랙 폭의 20~80%)");
            Assert.Less(ratio, 0.80f, "부분 채움이어야 한다(판정: 트랙 폭의 20~80%)");
        }

        /// <summary>
        /// 채움 **오른끝 세로 단면**을 재서 «네모 / 둥글다» 하나로 적는다. §1 «실제 화면을 본다» 몫으로 한 장(`screen_t546-upgbar`)을 같이 굽는다.
        ///
        /// ⚠ 단면을 재는 패스에서는 채움 **위에 겹치는 것들**(분절 눈금 `seg-box` · 하드 키라인 `keyline-box` · 남은시간 글자 `upg-time`)을
        /// 잠깐 끈다 — 그 셋은 채움 화소를 덮어 열마다 세는 수를 깎는다(끄지 않으면 «둥글다» 가 눈금 때문인지 끝 때문인지 못 가린다).
        /// 눈으로 보는 샷은 **끄기 전**에 굽는다 — 곧 사람이 보는 그림은 화면 그대로고, 자가 세는 그림만 채움의 홑겹이다.
        /// </summary>
        [UnityTest]
        public IEnumerator 채움_오른끝은_둥근_단면이고_네모_가설보다_둥근_가설에_맞는다()
        {
            yield return Boot();
            if (NoGraphics()) Assert.Ignore("그래픽 장치가 없다 — 화소는 CI 의 유니티 잡이 본다");
            ForgeHost h = ForgeHost.Instance;
            yield return OpenWithFrac(h, TargetFrac);

            Popup p = h.Meta.Popups.Find(ForgeInfoPopup.Name);
            Assert.IsNotNull(p, "확률 정보 팝업");
            RectTransform prog = Named(p.Root, "fi-prog");
            Assert.IsNotNull(prog, "진행바 칸(fi-prog)");
            RectTransform fill = Named(prog, "upg-fill");
            Assert.IsNotNull(fill, "채움(upg-fill)");
            Image fimg = fill.GetComponent<Image>();
            Assert.IsNotNull(fimg, "채움 그림");

            // §1 — 눈으로 보는 한 장(겹을 다 켠 화면 그대로).
            PlayShot.Capture("screen_t546-upgbar");

            // 자가 세는 패스 — 채움 위의 겹 셋만 끈다.
            string[] lids = { "seg-box", "keyline-box", "upg-time" };
            var off = new System.Collections.Generic.List<GameObject>();
            foreach (string lid in lids)
            {
                RectTransform rt = Named(prog, lid);
                if (rt != null && rt.gameObject.activeSelf) { rt.gameObject.SetActive(false); off.Add(rt.gameObject); }
            }
            Assert.Greater(off.Count, 0, "채움 위 겹을 하나도 못 찾았다 — 이름이 바뀌었으면 이 자의 목록도 같이 고쳐야 한다");
            yield return null;
            Canvas.ForceUpdateCanvases();

            int[] cols;
            string info;
            try
            {
                cols = ColumnProfile(fill, out info);
            }
            finally
            {
                foreach (GameObject go in off) go.SetActive(true);
            }
            Debug.Log("[T546] " + info);

            // 고원(채움이 온전히 서는 열의 높이)과 오른끝 열들.
            int plateau = 0, right = -1;
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] > plateau) plateau = cols[i];
                if (cols[i] > 0) right = i;
            }
            Assert.Greater(plateau, 6, "채움이 화면에 거의 안 칠해졌다 — " + info);
            Assert.Greater(right, 4, "채움 오른끝을 못 찾았다 — " + info);

            // 화면 자 — 상자 px → 화면 px 비(촬영 해상도가 기준 캔버스와 달라도 셈이 산다).
            float scale = plateau / Mathf.Max(1f, fill.rect.height);
            float r = (RadiusUi.Px("upg_progress_r_rem") - PopupKit.Line) * scale;
            Debug.Log("[T546] 고원 " + plateau + "화소 · 채움 상자 높이 " + fill.rect.height.ToString("0.0") + "px · 자 " + scale.ToString("0.000")
                      + " · 둥근 가설의 반지름 " + r.ToString("0.0") + "화소");
            if (r < 3f) Assert.Ignore("단면을 가릴 만큼 막대가 작다(반지름 " + r.ToString("0.0") + "화소) — 해상도를 올려야 잴 수 있다");

            // 두 가설을 같이 세운다 — 네모: 끝 열도 고원 그대로 / 둥글다: 반지름 r 의 원호만큼 줄어든다.
            int probe = 3;
            double eSquare = 0, eRound = 0;
            StringBuilder sb = new StringBuilder();
            for (int d = 0; d < probe; d++)
            {
                int got = cols[right - d];
                double dx = d + 0.5;                     // 끝에서 d 번째 열의 가운데
                double half = (plateau * 0.5 - r) + (dx < r ? System.Math.Sqrt(System.Math.Max(0.0, r * r - (r - dx) * (r - dx))) : r);
                double pred = System.Math.Min(plateau, System.Math.Max(0.0, half * 2.0));
                eSquare += System.Math.Abs(got - plateau);
                eRound += System.Math.Abs(got - pred);
                sb.Append("끝에서 ").Append(d).Append("번째 열 ").Append(got).Append("화소(네모 예측 ").Append(plateau)
                  .Append(" · 둥근 예측 ").Append(pred.ToString("0.0")).Append(") ");
            }
            Debug.Log("[T546] " + sb.ToString() + "· 어긋남 네모 " + eSquare.ToString("0.0") + " vs 둥글다 " + eRound.ToString("0.0"));

            bool rounded = eRound < eSquare;
            Assert.AreNotEqual(eRound, eSquare, "두 가설의 어긋남이 같다 — 이 단면으로는 못 가린다(" + sb.ToString() + ")");
            double win = rounded ? eRound : eSquare, lose = rounded ? eSquare : eRound;
            Assert.Less(win, lose * 0.5, "한쪽이 확실히 이기지 않았다(네모 " + eSquare.ToString("0.0") + " vs 둥글다 " + eRound.ToString("0.0")
                       + ") — 흐린 그림을 둥글다고 읽으면 안 된다 · " + sb.ToString());

            Assert.AreEqual(CloneRoundsRightEnd, rounded,
                "채움 오른끝이 " + (rounded ? "둥글다" : "네모다") + " 로 재졌는데 이 자의 기록(CloneRoundsRightEnd)은 "
                + (CloneRoundsRightEnd ? "둥글다" : "네모다") + " 다. 채움을 정본 꼴(네모 채움 + 둥근 트랙으로 자르기)로 고쳤다면 "
                + "그 커밋이 이 상수를 뒤집어야 한다 — " + sb.ToString());
        }

        /// <summary>
        /// 칸 하나를 화면에 그려 **열마다** 채움 색 화소 수를 센다(왼→오). 길은 T87 `ForgeUiTests.CountPixels` 와 같다
        /// (카메라 사본 → RenderTexture → ReadPixels · 배치모드에서 옳은 유일한 길 · 재는 카메라는 URP 후처리를 끈다 — 런 562 결정 564).
        /// </summary>
        static int[] ColumnProfile(RectTransform target, out string info)
        {
            UiRoot root = UiRoot.Instance;
            Canvas canvas = root.Canvas;
            RenderMode prevMode = canvas.renderMode;
            Camera prevCam = canvas.worldCamera;
            float prevPlane = canvas.planeDistance;
            RenderTexture prevActive = RenderTexture.active;
            int w = Mathf.Max(64, Screen.width), ht = Mathf.Max(64, Screen.height);
            RenderTexture rt = new RenderTexture(w, ht, 24, RenderTextureFormat.ARGB32);
            GameObject camGo = new GameObject("t546-pixel-cam");
            Camera cam = camGo.AddComponent<Camera>();
            Texture2D shot = null;
            try
            {
                if (Camera.main != null) cam.CopyFrom(Camera.main);
                ShotCam.CopyUrp(Camera.main, cam).renderPostProcessing = false;
                cam.rect = new Rect(0f, 0f, 1f, 1f);
                cam.targetTexture = rt;
                cam.ResetProjectionMatrix();
                cam.cullingMask = 1 << canvas.gameObject.layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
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

                Vector3[] corners = new Vector3[4];
                target.GetWorldCorners(corners);
                Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
                Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x)), 0, w - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x)), 0, w - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y)), 0, ht - 1);
                int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y)), 0, ht - 1);
                Assert.Greater((x1 - x0) * (y1 - y0), 64, target.name + " 칸이 화면에서 너무 작다(" + (x1 - x0 + 1) + "×" + (y1 - y0 + 1) + ")");

                Color32[] px = shot.GetPixels32();
                int[] cols = new int[x1 - x0 + 1];
                int total = 0;
                for (int x = x0; x <= x1; x++)
                {
                    int n = 0;
                    for (int y = y0; y <= y1; y++)
                    {
                        Color32 c = px[y * w + x];
                        // 채움은 `pp_blue`(#005dff) — 트랙(`pp_line` 검정)·바탕(검정)과 파랑으로 갈린다.
                        if (c.b >= 110 && c.b > c.r + 60 && c.b > c.g + 50) n++;
                    }
                    cols[x - x0] = n;
                    total += n;
                }
                info = target.name + " 칸 " + (x1 - x0 + 1) + "×" + (y1 - y0 + 1) + " 중 채움 색 " + total + "화소";
                return cols;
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
    }
}
