using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Forge.Game;
using Forge.Game.Ui;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T541 — 앱 틀(`UiRoot.App`)이 **제 상자 밖을 자른다**(정본 **43~46** `#app { position: relative; … overflow: hidden }`).
    ///
    /// 클론엔 그 한 겹이 없어서 소환 결과 연출(빛줄기·별·먼지)이 앱 상자 좌우로 **새 나갔다** — T33 95회차가
    /// 레터박스 여백이 있는 진단 샷을 **눈으로 열어** 찾았고 화소로도 셌다(`t179-summon` 640×480 · 앱 상자 x185 w270 ·
    /// 상자 **밖**에 검정 아닌 화소 **25,842** · `t179-reflect` **23,686** · 여백 있는 다른 진단 샷 열하나는 전부 **0**).
    /// ⚠ **9:16 에서는 안 보인다** — 앱이 화면을 채우면 샌 몫이 화면 밖이다. 그래서 채점(여백 없는 샷)에도 안 잡힌다.
    ///
    /// 이 자가 보는 것 셋:
    ///   ⓐ 앱 틀에 `RectMask2D` 가 있다(정본의 그 한 겹).
    ///   ⓑ 소환 결과 연출의 겹들이 **실제로 그 클립에 걸린다**(`CanvasRenderer.hasRectClipping`) — 마스크를 달아도
    ///      `maskable` 이 꺼져 있거나 중간에 캔버스가 끼면 안 걸리므로 «달았다» 와 «걸린다» 는 다른 칸이다.
    ///   ⓒ **가산 재질도 클립을 쓴다**(`_ClipRect` 를 쥔다) — `UiScreen.shader` 는 `UNITY_UI_CLIP_RECT` 로 알파에 클립을
    ///      곱하고 블렌드가 프리멀티플라이(`OneMinusDstColor One`)라 알파 0 이면 아무것도 더하지 않는다. 그 셋째 칸이
    ///      없으면 «마스크는 섰는데 빛줄기만 그대로 새는» 꼴을 아무도 못 본다(빛줄기·별이 바로 그 재질이다).
    /// ⚠ **3D 세계는 이 마스크에 안 걸린다**(`World` 는 `Camera.main` 이 그리는 씬이고 이 캔버스의 자식이 아니다) —
    ///   `t173-boss-warn` 의 여백 화소(세계 · 일부러 그런 것 · §1)는 **그대로여야 한다**. 그 확인은 진단 샷 몫이다.
    /// </summary>
    public class AppClipTests
    {
        static IEnumerator Boot()
        {
            PetSkillHost.SuppressSave = true;
            PetSkillHost.Seed = 20260912;
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
            Scene active = SceneManager.GetActiveScene();
            for (int i = 0; i < 600 && !(SkillPetSheet.Instance != null && SkillPetSheet.Instance.gameObject.scene == active
                                         && PetSkillHost.Ready && SkillBar.Instance != null); i++) yield return null;
            Assert.IsNotNull(UiRoot.Instance, "앱 틀이 서지 않았다");
        }

        [UnityTest]
        public IEnumerator 앱_틀이_제_상자_밖을_자르고_가산_겹도_그_클립에_걸린다()
        {
            yield return Boot();

            // ⓐ 앱 틀의 한 겹
            RectTransform app = UiRoot.Instance.App;
            Assert.IsNotNull(app, "`UiRoot.App`");
            RectMask2D mask = app.GetComponent<RectMask2D>();
            Assert.IsNotNull(mask, "정본 43~46 `#app { overflow: hidden }` — 앱 틀이 제 상자 밖을 자르는 겹이 없다(T541)");

            // ⓒ 가산 재질이 클립을 쥔다 — 이것이 없으면 빛줄기·별만 그대로 샌다
            Material screen = CraftFxPoly.Screen();
            Assert.IsNotNull(screen, "가산(screen) 재질");
            Assert.AreEqual(CraftFxPoly.ScreenShaderName, screen.shader.name, "가산 재질의 셰이더");
            // ⚠ **`Material.HasProperty("_ClipRect")` 로 묻지 마라 — 2차 수리(1차 판정 런 1454 가 이 칸에서 넘어졌다)**:
            //   `UI/Default` 꼴 셰이더는 `_ClipRect` 를 `Properties` 블록이 아니라 **CGPROGRAM 의 uniform** 으로만 두고,
            //   `RectMask2D` 는 그 값을 재질이 아니라 **`CanvasRenderer.EnableRectClipping`** 으로 먹인다.
            //   그래서 그 물음은 셰이더가 클립을 쓰든 안 쓰든 **언제나 false** 다(물음 자체가 틀렸다).
            //   옳은 물음은 «그 재질을 쓰는 겹이 **실제로 클립에 걸렸나**» 다 — 아래 ⓑ 가 그것을 센다.

            // ⓑ 새 나가던 그 연출 겹들이 실제로 클립에 걸린다
            TabBar tb = UiRoot.Instance.TabBar;
            if (tb.ActiveTab != "summon") tb.OnTab("summon");
            SkillPetSheet.Instance.Switch(SkillPetSheet.SubSkills);
            yield return null;
            PetSkillHost.Instance.Tickets = 10000;
            SkillPetSheet.Instance.Skills.SummonButton.onClick.Invoke();
            yield return null;
            yield return null;
            SkillSummonResultView v = SkillSummonResultView.Current;
            Assert.IsNotNull(v, "결과 연출 팝업");
            yield return null;          // 마스크가 자식들에 클립을 물리는 프레임

            // ⚠ **꺼진 겹은 세지 않는다 — 3차 수리(2차 판정 런 1455 가 이 칸에서 넘어졌다: 195개 중 187)**:
            //   `MaskableGraphic` 은 `OnEnable` 에서 제 `RectMask2D` 에 **등록**된다 — 한 번도 켜진 적 없는 겹은
            //   클립 대상 목록에 아예 없어서 `hasRectClipping` 이 false 다(마스크 탓이 아니다 · 연출은 켜질 때 등록된다).
            //   그래서 **켜진 겹**만 센다. 그래도 어긋나면 **이름을 같이 찍는다** — 다음 사람이 그 자리를 바로 본다.
            // ⚠ **한 프레임만 보고 세지 마라 — 4차 수리(3차 판정 런 1458 이 «188 중 187 · 안 걸린 겹 `sr-reflect`» 로 넘어졌다)**:
            //   클립은 `RectMask2D.PerformClipping` 이 **캔버스 갱신**에서 물리고, 겹이 새로 등록된 프레임에는
            //   아직 안 물려 있다(유니티는 등록 때 `m_ForceClip` 을 세워 **다음** 갱신에 물린다). 바닥 반사는
            //   제 Image 를 꺼 두고 판을 구운 뒤 **그 자리에서 켜므로**(`SummonFx` 319~333) 꼭 그 경계에 걸린다.
            //   그래서 **몇 프레임 지켜본다** — 끝까지 안 걸리면 그때가 진짜 결함이고 이름이 찍힌다.
            int seen = 0, clipped = 0, additive = 0, addClipped = 0;
            List<string> loose = new List<string>();
            for (int frame = 0; frame < 12; frame++)
            {
                seen = 0; clipped = 0; additive = 0; addClipped = 0;
                loose.Clear();
                foreach (MaskableGraphic g in v.GetComponentsInChildren<MaskableGraphic>(true))
                {
                    if (g.canvasRenderer == null || !g.isActiveAndEnabled) continue;
                    seen++;
                    bool rc = g.canvasRenderer.hasRectClipping;
                    if (rc) clipped++;
                    else if (loose.Count < 8) loose.Add(g.name);
                    if (g.material != null && g.material.shader != null
                        && g.material.shader.name == CraftFxPoly.ScreenShaderName)
                    {
                        additive++;
                        if (rc) addClipped++;
                    }
                    Assert.IsTrue(g.maskable,
                        "«" + g.name + "» 이 `maskable = false` 다 — 앱 틀의 클립이 그 겹을 못 자른다(T541)");
                }
                if (seen > 10 && seen == clipped && additive > 0 && additive == addClipped) break;
                yield return null;
            }
            Assert.Greater(seen, 10, "연출 겹을 하나도 못 찾았다 — 잰 수 " + seen);
            Assert.AreEqual(seen, clipped,
                "켜진 연출 겹 " + seen + "개 중 " + clipped + "개만 앱 틀의 클립에 걸린다 — 마스크를 **달았다** 와 "
                + "실제로 **걸린다** 는 다른 말이다(중간에 캔버스가 끼거나 `maskable` 이 꺼지면 안 걸린다 · T541) · "
                + "안 걸린 겹: " + string.Join(" · ", loose.ToArray()));
            Assert.Greater(additive, 0,
                "가산 재질을 쓰는 겹이 하나도 없다 — 이 자가 겨누는 그 겹(빛줄기·별·스파크)을 못 보고 있다");
            // ⓒ **가산 겹도 클립에 걸린다** — 새 나가던 것이 바로 이 재질이라 이 칸이 이 절의 과녁이다.
            //   (`UiScreen.shader` 가 `UNITY_UI_CLIP_RECT` 로 알파에 클립을 곱하고 블렌드가 프리멀티플라이라
            //    알파 0 이면 아무것도 더하지 않는다 — 그 사실의 **결과**를 여기서 잰다.)
            Assert.AreEqual(additive, addClipped,
                "가산 겹 " + additive + "개 중 " + addClipped + "개만 클립에 걸린다 — 마스크가 서도 그 겹만 그대로 샌다(T541)");
            v.Close();
            yield return null;
        }
    }
}
