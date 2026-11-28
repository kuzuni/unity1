using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Forge.Game;
using Forge.Game.Ui;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T483 — 스킬 상세 팝업: 정본 5237 `.skd-card { width: 74.95% }` 는 «원본 흰 면 371/495» 라 흰 면 = `skd_w_f`(상자 = 흰 면 + 테 둘) ·
    /// `min-height: 20rem` 은 최솟값 · 5259 `.skd-btn` 은 높이 선언이 없어 내용(글자 1.02rem × normal + 패딩 .68 × 2 + 키라인 둘)이 정한다 — 표의 근거 없는 `skd_btn_h_rem` 2.75 를 걷었다.
    /// </summary>
    public class SkillDetailBoxTests
    {
        static IEnumerator Boot()
        {
            PetSkillHost.SuppressSave = true;
            PetSkillHost.Seed = 20260912;
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
            Scene active = SceneManager.GetActiveScene();
            for (int i = 0; i < 600 && !(SkillPetSheet.Instance != null && SkillPetSheet.Instance.gameObject.scene == active && PetSkillHost.Ready && SkillBar.Instance != null); i++) yield return null;
            Assert.IsNotNull(SkillPetSheet.Instance, "소환 시트가 서지 않았다");
            Assert.IsTrue(PetSkillHost.Ready);
            yield return null;
        }

        static SkillPetSheet Sheet { get { return SkillPetSheet.Instance; } }
        static PetSkillHost Host { get { return PetSkillHost.Instance; } }

        [Test]
        public void 표는_버튼_글자_1_02rem_과_세로_패딩_68rem_을_쥐고_옛_고정_높이는_없다()
        {
            Assert.AreEqual(1.02f, PetSkillStyle.L("skd_btn_font_rem"), 1e-6f, "정본 5259 .skd-btn 1.02rem");
            Assert.AreEqual(0.68f, PetSkillStyle.L("skd_btn_pad_y_rem"), 1e-6f, "정본 5259 padding .68rem 0");
            Assert.AreEqual(20f, PetSkillStyle.L("skd_min_h_rem"), 1e-6f, "정본 5237 min-height 20rem 은 최솟값으로 남는다");
            Assert.AreEqual(0.7495f, PetSkillStyle.L("skd_w_f"), 1e-6f, "정본 5237 width 74.95% — 흰 면의 수");
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => PetSkillStyle.L("skd_btn_h_rem"), "정본에 없던 고정 높이 2.75 는 표에서 걷었다");
        }

        [UnityTest]
        public IEnumerator 스킬_상세_카드는_흰_면이_표값이고_버튼_둘은_내용_높이로_같으며_카드는_20rem_이상이다()
        {
            yield return Boot();
            TabBar tb = UiRoot.Instance.TabBar;
            if (tb.ActiveTab != "summon") tb.OnTab("summon");
            Sheet.Switch(SkillPetSheet.SubSkills);
            yield return null;
            string id = Host.Skills.State.Skills.KeyAt(0);
            Sheet.Skills.OpenSkillDetail(id);
            yield return null; yield return null;
            Assert.IsTrue(Sheet.Modal.IsOpen(SkillPanel.DetailModal), "스킬 상세가 열린다");
            Canvas.ForceUpdateCanvases();
            PetSkillModal.Handle h = Sheet.Modal.Find(SkillPanel.DetailModal);
            RectTransform card = h.Card;
            float line3 = PetSkillKit.Line3;
            Assert.AreEqual(PetSkillStyle.L("skd_w_f") * UiKit.RefW, card.rect.width - line3 * 2f, 0.5f, "카드 흰 면(상자 − 테 둘) = skd_w_f × 앱 폭(정본 «원본 흰 면 371/495»)");
            Assert.GreaterOrEqual(card.rect.height, PetSkillStyle.Px("skd_min_h_rem") - 0.5f, "카드 높이 ≥ 20rem(최솟값)");
            RectTransform up = h.Content.Find("btn-upgrade") as RectTransform, eq = h.Content.Find("btn-equip") as RectTransform;
            Assert.IsNotNull(up, "업그레이드 버튼"); Assert.IsNotNull(eq, "장착 버튼");
            var face = UiFont.Primary.faceInfo;
            float one = PetSkillStyle.Px("skd_btn_font_rem") * (face.lineHeight / face.pointSize) + PetSkillStyle.Px("skd_btn_pad_y_rem") * 2f + line3 * 2f;
            bool maxed = up.Find("sub") != null;
            float want = (maxed ? 2f : 1f) * PetSkillStyle.Px("skd_btn_font_rem") * (face.lineHeight / face.pointSize) + PetSkillStyle.Px("skd_btn_pad_y_rem") * 2f + line3 * 2f;
            Assert.AreEqual(want, up.rect.height, 0.5f, "업그레이드 버튼 높이 = 줄 수 × 1.02rem × normal + .68rem × 2 + 키라인 둘(만렙이면 두 줄)");
            Assert.AreEqual(up.rect.height, eq.rect.height, 0.5f, "두 버튼은 같은 높이(정본 .skd-btns flex 행)");
            Assert.AreEqual(up.anchoredPosition.y, eq.anchoredPosition.y, 0.5f, "두 버튼은 같은 줄");
            Assert.Greater(one, 2.75f * PetSkillStyle.RemPx + 0.5f, "한 줄 내용 높이가 옛 고정값 2.75rem 보다 크다(정본 계약 ≈3.17rem)");
            // 패시브 알약·라벨이 버튼 위에 있고 머리와 안 겹친다
            RectTransform pill = h.Content.Find("skd-passive") as RectTransform, label = h.Content.Find("skd-passive-label") as RectTransform, orbcol = h.Content.Find("skd-orbcol") as RectTransform;
            Assert.IsNotNull(pill); Assert.IsNotNull(label); Assert.IsNotNull(orbcol);
            float pillBottom = -pill.anchoredPosition.y + pill.rect.height, btnTop = -up.anchoredPosition.y;
            Assert.LessOrEqual(pillBottom, btnTop + 0.5f, "패시브 알약은 버튼 줄 위에 있다(안 겹친다)");
            float headBottom = -orbcol.anchoredPosition.y + orbcol.rect.height, labelTop = -label.anchoredPosition.y;
            Assert.LessOrEqual(headBottom, labelTop + 0.5f, "머리(오브 열)와 패시브 라벨이 안 겹친다");
            Debug.Log("[T483] 카드 " + card.rect.width.ToString("0.0") + "×" + card.rect.height.ToString("0.0") + " · 흰 면 " + ((card.rect.width - line3 * 2f) / UiKit.RefW * 100f).ToString("0.00") + "%W · 버튼 " + up.rect.height.ToString("0.0") + "px(" + (up.rect.height / PetSkillStyle.RemPx).ToString("0.00") + "rem · " + (up.rect.height / UiKit.RefH * 100f).ToString("0.00") + "%H) · 만렙 " + maxed);
            h.XButton.onClick.Invoke();
            yield return null;
        }

        /// <summary>
        /// T550 — **다섯 자식이 모두 카드 패딩 안에서 시작하는가**. 정본 5237 `.skd-card { padding: 1rem **.9rem** 2.93rem }` 이라
        /// 자식들의 0 은 **그 패딩 뒤**고, 5258 `.skd-btns { padding: 0 .99rem }`·5253 `.skd-passive { margin: .25rem 1.35rem .9rem }`·라벨 2.29rem 은
        /// **그 위에 더해지는** 값이다. 클론은 머리 둘만 `padX` 를 보고 **아래 셋은 카드 상자 끝**에서 재고 있었다(검수 Q 69회차 · 런 1473:
        /// 버튼 행 왼끝 **15.37%W** ↔ 정본 셈 18.34 ↔ 원작 19.59).
        ///
        /// ⚡ **수를 코드에 안 박는다** — 세 자리의 기대값을 표(`PetSkillUi.json`)에서 읽어 `padX + 표값` 으로 센다. 그래서 표가 정본 쪽으로
        /// 움직이면 이 자도 같이 움직이고, **재는 식이 다시 `w` 로 되돌아가면** 그 자리에서 빨개진다.
        /// ⚠ 세로·틈·폭 비는 T483 몫이라 안 건드린다 — 이 자는 **왼끝과 폭** 만 본다(틈은 «안 변했나» 로만 센다).
        /// </summary>
        [UnityTest]
        public IEnumerator 스킬_상세의_다섯_자식이_모두_카드_가로_패딩_안에서_시작한다()
        {
            yield return Boot();
            TabBar tb = UiRoot.Instance.TabBar;
            if (tb.ActiveTab != "summon") tb.OnTab("summon");
            Sheet.Switch(SkillPetSheet.SubSkills);
            yield return null;
            string id = Host.Skills.State.Skills.KeyAt(0);
            Sheet.Skills.OpenSkillDetail(id);
            yield return null; yield return null;
            Assert.IsTrue(Sheet.Modal.IsOpen(SkillPanel.DetailModal), "스킬 상세가 열린다");
            Canvas.ForceUpdateCanvases();
            PetSkillModal.Handle h = Sheet.Modal.Find(SkillPanel.DetailModal);
            RectTransform card = h.Card;

            float padX = PetSkillStyle.Px("skd_pad_x_rem");
            // 재는 바탕을 못박는다 — 자식들은 `Content` 안에 놓이고 `Content` 는 카드를 꽉 채운다(`UiKit.Box` → `Fill`).
            //   그 둘이 어긋나면 «패딩 안인가» 라는 물음 자체가 틀린 바탕에서 세워진다.
            Assert.AreEqual(card.rect.width, ((RectTransform)h.Content).rect.width, 0.5f, "Content 는 카드를 꽉 채운다(자식 좌표의 바탕)");
            float w = card.rect.width, inner = w - padX * 2f;
            RectTransform orbcol = h.Content.Find("skd-orbcol") as RectTransform;
            RectTransform name = h.Content.Find("skd-name") as RectTransform;
            RectTransform up = h.Content.Find("btn-upgrade") as RectTransform;
            RectTransform eq = h.Content.Find("btn-equip") as RectTransform;
            RectTransform pill = h.Content.Find("skd-passive") as RectTransform;
            RectTransform label = h.Content.Find("skd-passive-label") as RectTransform;
            foreach (RectTransform rt in new[] { orbcol, name, up, eq, pill, label }) Assert.IsNotNull(rt, "자식 상자");

            // ⓐ 다섯 자식 전부 — 왼끝이 패딩보다 안쪽이고 오른끝이 패딩보다 안쪽이다(카드 상자 끝에서 재면 여기서 걸린다).
            foreach (RectTransform rt in new[] { orbcol, name, up, pill, label })
            {
                float l = rt.anchoredPosition.x, r = l + rt.rect.width;
                Assert.GreaterOrEqual(l, padX - 0.5f, rt.name + " 왼끝이 카드 가로 패딩(" + padX.ToString("0.0") + "px) 밖에서 시작한다 — " + l.ToString("0.0") + "px");
                Assert.LessOrEqual(r, w - padX + 0.5f, rt.name + " 오른끝이 카드 가로 패딩 밖으로 나간다 — " + r.ToString("0.0") + "px(카드 " + w.ToString("0.0") + "px)");
            }

            // ⓑ 세 자리의 왼끝 = padX + 그 자리의 표값(수를 코드에 안 박는다)
            float bpad = PetSkillStyle.Px("skd_btn_pad_x_rem"), bgap = PetSkillStyle.Px("skd_btn_gap_rem");
            float pmx = PetSkillStyle.Px("skd_passive_mx_rem"), plab = PetSkillStyle.Px("skd_passive_pad_rem");
            Assert.AreEqual(padX + bpad, up.anchoredPosition.x, 0.5f, "버튼 행 왼끝 = 카드 패딩 + `skd_btn_pad_x_rem`(정본 5258 `.skd-btns { padding: 0 .99rem }`)");
            Assert.AreEqual(padX + pmx, pill.anchoredPosition.x, 0.5f, "패시브 알약 왼끝 = 카드 패딩 + `skd_passive_mx_rem`(정본 5253 좌우 1.35rem)");
            Assert.AreEqual(padX + plab, label.anchoredPosition.x, 0.5f, "패시브 라벨 왼끝 = 카드 패딩 + `skd_passive_pad_rem`");
            Assert.AreEqual(inner - pmx * 2f, pill.rect.width, 0.5f, "알약 폭 = 카드 안쪽 폭 − 좌우 여백 둘");
            Assert.AreEqual(inner - plab, label.rect.width, 0.5f, "라벨 폭 = 카드 안쪽 폭 − 왼쪽 패딩(정본 5252 `padding-left: 2.29rem` 은 블록 **안쪽**을 먹는다 — 그래서 오른끝이 카드 패딩에 딱 닿는다)");
            Assert.AreEqual(w - padX, label.anchoredPosition.x + label.rect.width, 0.5f, "라벨 오른끝 = 카드 안쪽 오른끝(폭을 `inner` 로 두면 2.29rem 넘어간다 — 런 1478 이 그렇게 빨갰다)");

            // ⓒ 버튼 둘 — 안쪽 폭을 틈 하나로 나눠 쓴다(틈은 T483 몫이라 «안 변했나» 로만 본다)
            Assert.AreEqual((inner - bpad * 2f - bgap) * 0.5f, up.rect.width, 0.5f, "버튼 폭 = (안쪽 폭 − 좌우 패딩 둘 − 틈) ÷ 2");
            Assert.AreEqual(up.rect.width, eq.rect.width, 0.5f, "두 버튼은 같은 폭");
            Assert.AreEqual(bgap, eq.anchoredPosition.x - (up.anchoredPosition.x + up.rect.width), 0.5f, "두 버튼 틈 = `skd_btn_gap_rem`(이 절이 안 건드리는 수다)");
            Assert.AreEqual(w - padX - bpad, eq.anchoredPosition.x + eq.rect.width, 0.5f, "오른쪽 버튼 오른끝 = 카드 패딩 + 버튼 패딩 안쪽(좌우가 대칭이다)");

            // 두 바탕을 **같이** 찍는다 — 등재문·원작 샷의 %W 는 **앱 왼끝 기준**이고 `anchoredPosition` 은 **카드 기준**이다.
            //   1회차에 카드 기준 6.37%W 를 찍어 놓고 판정 창(18.1~19.7%W)과 나란히 읽으면 «창을 한참 벗어났다» 로 잘못 읽힌다 — 그 환산을 자가 한다.
            float cardL = (w - UiKit.RefW) * -0.5f;   // 카드는 앱 가운데에 선다(모달) — 앱 왼끝에서 카드 왼끝까지
            Debug.Log("[T550] 카드 " + w.ToString("0.0") + "px(앱 왼끝 +" + cardL.ToString("0.0") + "px) · 패딩 " + padX.ToString("0.0")
                      + "px · 버튼 행 왼끝 " + ((cardL + up.anchoredPosition.x) / UiKit.RefW * 100f).ToString("0.00") + "%W(앱 기준 · 카드 기준 "
                      + (up.anchoredPosition.x / UiKit.RefW * 100f).ToString("0.00") + ") · 버튼 폭 "
                      + (up.rect.width / UiKit.RefW * 100f).ToString("0.00") + "%W · 틈 " + (bgap / UiKit.RefW * 100f).ToString("0.00")
                      + "%W · 알약 왼끝 " + ((cardL + pill.anchoredPosition.x) / UiKit.RefW * 100f).ToString("0.00") + "%W(앱 기준) · 라벨 오른끝 "
                      + ((cardL + label.anchoredPosition.x + label.rect.width) / UiKit.RefW * 100f).ToString("0.00") + "%W(앱 기준)");
            h.XButton.onClick.Invoke();
            yield return null;
        }
    }
}
