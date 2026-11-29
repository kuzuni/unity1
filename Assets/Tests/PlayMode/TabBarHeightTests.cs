using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Forge.Core.Save;
using Forge.Game;
using Forge.Game.Ui;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T556 — **하단 탭바 높이는 «정본 계약 한 수»에서 나온다**(정본 `css/style.css` **3487** `--tabbar-h: 5rem`).
    ///
    /// 종전 표값 `tabbar_top` **0.9025** 는 **원작 샷 한 장의 화소비**(y805/892)였다 — 그 샷의 탭바는 **9.75%H** 인데
    /// 정본은 그 줄 주석에 «원본 실측 **9.42~9.57%H**» 를 적어 두었고 5rem 은 **9.48%H** 다. 곧 종전 값은
    /// **정본이 제 입으로 적은 범위 밖**이었고 그래서 클론 탭바가 **3px 두껍고 그 위 모든 것이 3px 밀려** 있었다
    /// (검수 Q 72회차 · 런 1480·1489·1492 셋에서 탭바 위끝이 **한 화소도 안 움직였다** — 새 회귀가 아니라 **표가 틀린 것**).
    /// ⚠ **샷으로 되돌리지 마라** — `shot-042356`(490×871)은 9.18%H, 892짜리 샷은 9.75%H 다. **샷마다 다르다**.
    /// 그래서 정본이 **rem 한 수**로 못박고 범위는 주석에 적었다. 따를 것은 **5rem** 이다.
    ///
    /// 이 자가 지키는 것 둘:
    /// <list type="number">
    /// <item><b>표 두 줄이 어긋나지 않는다</b> — `1 − tabbar_top == tabbar_h_rem × rem_h`. 한쪽만 고치면 여기서 걸린다(그 둘은 **같은 계약의 두 얼굴**이다).</item>
    /// <item><b>화면의 띠가 그 수로 선다</b> — 탭바 바깥 상자 높이 = **5rem**(±1px) · 위 테(`line`)는 **그 안**에 있다(바깥 상자를 안 키운다 — 정본 전역 `box-sizing: border-box`).</item>
    /// </list>
    /// </summary>
    public class TabBarHeightTests
    {
        static IEnumerator Boot()
        {
            try { if (System.IO.File.Exists(SaveIo.SavePath)) System.IO.File.Delete(SaveIo.SavePath); } catch (System.Exception) { }
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
            float t = 0f;
            while (!(MetaHost.Ready && UiRoot.Instance != null && UiRoot.Instance.TabBar != null) && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(MetaHost.Ready, "MetaHost 가 20초 안에 준비되지 않았다");
            yield return null;
        }

        [TearDown]
        public void CleanSave()
        {
            try { if (System.IO.File.Exists(SaveIo.SavePath)) System.IO.File.Delete(SaveIo.SavePath); } catch (System.Exception) { }
        }

        [Test]
        public void 표는_정본_5rem_을_쥐고_탭바_상단은_그_한_수에서_나온다()
        {
            float hRem = UiKit.L("tabbar_h_rem");
            float remH = UiKit.L("rem_h");
            float top = UiKit.L("tabbar_top");
            Assert.AreEqual(5f, hRem, 1e-6f, "정본 3487 `--tabbar-h: 5rem`");
            Assert.AreEqual(hRem * remH, 1f - top, 1e-6f,
                "표 두 줄이 어긋났다 — `1 − tabbar_top`(" + (1f - top).ToString("0.000000") + ") ≠ `tabbar_h_rem × rem_h`("
                + (hRem * remH).ToString("0.000000") + "). 둘은 같은 계약의 두 얼굴이다(T556).");
            // 정본이 제 입으로 적은 범위 — 5rem 은 그 안이고(9.48%) 종전 0.9025(9.75%)는 그 밖이었다.
            float pct = (1f - top) * 100f;
            Assert.Greater(pct, 9.42f, "정본 3487 주석의 원본 실측 하한(9.42%H)");
            Assert.Less(pct, 9.57f, "정본 3487 주석의 원본 실측 상한(9.57%H) — 종전 9.75%H 는 이 밖이었다");
            Assert.Greater(Mathf.Abs(0.9025f - top), 1e-4f, "표값이 옛 샷 화소비(0.9025)로 되돌아갔다");
        }

        [UnityTest]
        public IEnumerator 화면의_탭바_띠가_5rem_으로_서고_위_테는_그_안에_있다()
        {
            yield return Boot();
            Canvas.ForceUpdateCanvases();
            yield return null;

            RectTransform band = UiRoot.Instance.TabBar.GetComponent<RectTransform>();
            Assert.IsNotNull(band, "탭바 띠");
            float want = UiKit.L("tabbar_h_rem") * UiKit.L("rem_h") * UiKit.RefH;
            Assert.AreEqual(want, band.rect.height, 1f,
                "탭바 바깥 상자 높이 = 5rem(" + want.ToString("0.0") + "px) · 지금 " + band.rect.height.ToString("0.0") + "px");

            // 위 테는 띠 **안**에 있다 — 정본 전역 `box-sizing: border-box` 라 `border-top` 이 높이를 안 키운다.
            RectTransform line = band.Find("line") as RectTransform;
            Assert.IsNotNull(line, "위 테(line)");
            Assert.LessOrEqual(line.rect.height, UiKit.L("line_px") + 0.01f, "위 테 두께 = line_px");
            Vector3[] b4 = new Vector3[4], l4 = new Vector3[4];
            band.GetWorldCorners(b4);
            line.GetWorldCorners(l4);
            Assert.LessOrEqual(l4[1].y, b4[1].y + 0.01f, "위 테가 띠 위끝보다 위로 삐져나왔다 — 그러면 바깥 상자가 테만큼 커진 것이다");
            Assert.GreaterOrEqual(l4[0].y, b4[0].y - 0.01f, "위 테가 띠 아래끝 밖으로 나갔다");
            Debug.Log("[T556] 탭바 띠 " + band.rect.height.ToString("0.0") + "px(계약 " + want.ToString("0.0")
                      + "px = " + ((1f - UiKit.L("tabbar_top")) * 100f).ToString("0.00") + "%H) · 위 테 " + line.rect.height.ToString("0.0") + "px");
        }
    }
}
