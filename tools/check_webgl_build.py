#!/usr/bin/env python3
# -*- coding: utf-8 -*-
u"""T552 — `Build (WebGL · Android)` 워크플로의 **최근 main 런**을 보는 눈(보고 전용).

왜 있나: §0-6 의 눈(`check_unity_green`)은 **`ci.yml` 만** 부르고(1566·1577) `name == 'CI'` 만 남긴다(1304).
`tools/` 전체에 `build-webgl` 문자열이 **0건**이었다 — 곧 그 워크플로가 main 에서 빨개도 **어느 자도 말하지 않는다**.
실측(검수 Q 70회차): 런 **46201986357**(23:31 · `schedule`)이 `Playwright Chromium` 한 칸으로 빨갰고,
`unity-builder`(실제 굽기)는 **초록**인데 `gh-pages 로 배포` 가 **건너뛰었다**.

왜 **막지 않나**(`report`): 이 워크플로는 `schedule` 이고 `UNITY_LICENSE`·러너 사정(apt 소스가 반쪽이던 그 런)에 매여
**코드와 무관한 빨강**이 섞인다. 막으면 남의 회차가 그 빨강에 걸려 멈춘다 — 결정 690 이 §7 대조표에 쓴 길 그대로다.

말버릇 둘(판정이 그렇게 적었다):
  · **초록 런에는 아무 말도 안 한다** — 조용한 것이 기본값이다.
  · 빨간 런에는 «**어느 칸 · 어느 커밋 · 어느 때**» 를 한 줄에 적는다. 거기에 «굽기는 초록이었나 · 배포는 갔나» 를 덧붙인다
    — 그 둘이 이 절이 아픈 까닭이기 때문이다(깨진 것이 **빌드가 아니라 설치 도구**일 때).

쓰기:
    python3 tools/check_webgl_build.py            # 최근 main 런 하나를 본다(API 를 못 부르면 조용히 0)
    python3 tools/check_webgl_build.py --self-test
"""
from __future__ import print_function

import io
import json
import os
import sys

API_REPO = os.environ.get('CHECK_WEBGL_REPO', 'kuzuni/unity1')
API_TIMEOUT = 8
WORKFLOW = 'build-webgl.yml'

# 이 칸들이 «굽기» 와 «배포» 다 — 이름이 바뀌면 여기 한 곳만 고친다.
BUILD_STEP = 'unity-builder'
DEPLOY_STEP = 'gh-pages'
SMOKE_STEP = '스모크'


def _api_json(url):
    import urllib.request
    req = urllib.request.Request(url, headers={'Accept': 'application/vnd.github+json',
                                               'User-Agent': 'check_webgl_build'})
    tok = os.environ.get('GITHUB_TOKEN') or os.environ.get('GH_TOKEN')
    if tok:
        req.add_header('Authorization', 'Bearer ' + tok)
    with urllib.request.urlopen(req, timeout=API_TIMEOUT) as r:
        return json.loads(r.read().decode('utf-8'))


def latest_main_run(runs):
    u"""완료된 main 런 중 가장 새 것(런 번호 기준). 없으면 None."""
    done = [r for r in (runs or [])
            if str(r.get('status')) == 'completed' and str(r.get('head_branch')) == 'main']
    if not done:
        return None
    done.sort(key=lambda r: int(r.get('run_number') or 0))
    return done[-1]


def _steps(jobs):
    u"""잡 목록 → [(잡 이름, 칸 이름, 결말)] (칸 차례 그대로)."""
    out = []
    for j in (jobs or []):
        for s in (j.get('steps') or []):
            out.append((str(j.get('name') or ''), str(s.get('name') or ''), str(s.get('conclusion') or '')))
    return out


def _find(steps, needle):
    for job, name, concl in steps:
        if needle in name:
            return (job, name, concl)
    return None


def lines_for(run, jobs):
    u"""찍을 줄들. **초록이면 빈 목록**(조용하다)."""
    if run is None:
        return []
    concl = str(run.get('conclusion') or '')
    if concl == 'success':
        return []
    num = run.get('run_number')
    sha = str(run.get('head_sha') or '')[:7]
    when = str(run.get('created_at') or '')
    head = u"✗ build-webgl %s — 런 #%s(%s) %s" % (concl or u'결말 없음', num, sha, when)
    steps = _steps(jobs)
    bad = [(job, name) for job, name, c in steps if c == 'failure']
    skipped = [name for _job, name, c in steps if c == 'skipped']
    if bad:
        head += u" · 빨간 칸: " + u" · ".join(u"%s/%s" % (j, n) for j, n in bad[:3])
    else:
        head += u" · 빨간 칸을 못 찾았다(잡 목록을 못 불렀거나 런 바깥에서 끊겼다)"
    out = [head]
    build = _find(steps, BUILD_STEP)
    deploy = _find(steps, DEPLOY_STEP)
    smoke = _find(steps, SMOKE_STEP)
    if build and build[2] == 'success' and deploy and deploy[2] != 'success':
        out.append(u"  ⚑ **굽기는 초록인데 배포가 안 갔다** — `%s` %s · `%s` %s."
                   u" 깨진 것이 **빌드가 아니라 도구**면 배포를 끄지 않는 것이 이 워크플로의 뜻이다(T552 ⓑ)."
                   % (build[1], build[2], deploy[1], deploy[2] or u'없음'))
    if smoke and smoke[2] == 'skipped':
        out.append(u"  · 스모크(`%s`)가 **돌지도 못했다** — «돌아서 빨간» 것과 다르다(돌아서 빨간 것은 여전히 배포를 막는다 · T26)." % smoke[1])
    if skipped:
        out.append(u"  · 건너뛴 칸 %d개: %s" % (len(skipped), u" · ".join(skipped[:4])))
    out.append(u"  ⇒ 이 자는 **막지 않는다**(report) — `schedule` 런이고 러너·라이선스 사정이 섞인다. 임자를 찾기 전에 **그 런의 로그를 먼저 읽어라**.")
    return out


# ───────────────────────── 배선 눈(T552 ⓑ) ─────────────────────────
#
# ⓑ 의 산 증거는 «설치가 **실제로** 깨진 런» 에서만 나오는데 그것은 러너 쪽 흔들림이라 불러낼 수 없다
# (불러내려면 main 에 일부러 깨진 커밋을 밀어야 한다 — 그건 안 한다). 그래서 **배선 자체**를 기계가 지킨다:
# 네 고리(설치 칸이 무르게 실패한다 · 스모크는 그 칸이 초록일 때만 돈다 · 배포는 스모크가 **빨갛지 않으면** 간다 ·
# 맨 끝 칸이 런을 다시 빨강으로 닫는다)가 하나라도 풀리면 여기서 걸린다.

WF_PATH = '.github/workflows/build-webgl.yml'


def _blocks(text):
    """워크플로 글 → [(칸 머리줄, 그 칸의 줄들)] (들여쓰기로 가른다)."""
    lines = text.split('\n')
    out = []
    cur = None
    for ln in lines:
        st = ln.strip()
        if st.startswith('- name:') or st.startswith('- uses:'):
            if cur:
                out.append(cur)
            cur = (st, [ln])
        elif cur is not None:
            if st and not ln.startswith(' ' * 8) and not st.startswith('#'):
                out.append(cur)
                cur = None
            else:
                cur[1].append(ln)
    if cur:
        out.append(cur)
    return out


def _block_with(blocks, needle):
    for head, body in blocks:
        if needle in head:
            return (head, body)
    return None


def _id_of(body):
    for ln in body:
        st = ln.strip()
        if st.startswith('id:'):
            return st.split(':', 1)[1].strip()
    return None


def _if_of(body):
    for ln in body:
        st = ln.strip()
        if st.startswith('if:'):
            return st.split(':', 1)[1].strip()
    return None


def wiring_problems(text):
    """T552 ⓑ 의 네 고리를 센다 — 문제 줄 목록(빈 목록이면 배선이 산 것)."""
    probs = []
    blocks = _blocks(text)
    pw = _block_with(blocks, 'Playwright Chromium')
    if pw is None:
        return [u"`Playwright Chromium` 칸이 없다 — 이름이 바뀌었으면 이 자의 바늘도 같이 고쳐라"]
    pw_id = _id_of(pw[1])
    body = u"\n".join(pw_id and pw[1] or pw[1])
    if 'continue-on-error: true' not in body:
        probs.append(u"설치 칸에 `continue-on-error: true` 가 없다 — 한 칸이 깨지면 배포까지 또 꺼진다(ⓑ 가 풀렸다)")
    if not pw_id:
        probs.append(u"설치 칸에 `id:` 가 없다 — 아래 칸들이 그 결말을 가리킬 수가 없다")
    smoke = _block_with(blocks, u'스모크')
    if smoke is None:
        probs.append(u"배포 스모크 칸이 없다")
        return probs
    smoke_id = _id_of(smoke[1])
    sif = _if_of(smoke[1]) or ''
    if pw_id and ("steps.%s.outcome == 'success'" % pw_id) not in sif:
        probs.append(u"스모크 칸이 «설치가 초록일 때만» 돌지 않는다(지금 if: %s)" % (sif or u'없음'))
    if not smoke_id:
        probs.append(u"스모크 칸에 `id:` 가 없다 — 배포가 그 결말을 가리킬 수가 없다")
    dep = _block_with(blocks, 'gh-pages 로 배포')
    if dep is None:
        probs.append(u"`gh-pages 로 배포` 칸이 없다")
    else:
        dif = _if_of(dep[1]) or ''
        if smoke_id and ("steps.%s.outcome != 'failure'" % smoke_id) not in dif:
            probs.append(u"배포가 «스모크가 빨갛지 않으면» 가지 않는다(지금 if: %s) — `== 'success'` 로 적으면 «돌지도 못한 것» 까지 막는다" % (dif or u'없음'))
    last = None
    for head, bd in blocks:
        bif = _if_of(bd) or ''
        if pw_id and ("steps.%s.outcome == 'failure'" % pw_id) in bif:
            last = (head, bd)
    if last is None:
        probs.append(u"설치가 깨졌을 때 **런을 다시 빨강으로 닫는 칸**이 없다 — 조용한 초록이 되어 ⓐ 의 눈이 아무것도 못 본다")
    elif 'exit 1' not in u"\n".join(last[1]):
        probs.append(u"그 칸이 `exit 1` 로 끝나지 않는다 — 빨강으로 닫히지 않는다")
    return probs


def main(argv):
    if '--self-test' in argv:
        return self_test()
    # ⓑ 배선 눈 — API 없이도 늘 돈다(이것이 «일부러 깨뜨린 런» 대신 ⓑ 를 지킨다).
    if os.path.exists(WF_PATH):
        probs = wiring_problems(io.open(WF_PATH, encoding='utf-8').read())
        for pr in probs:
            print(u"✗ 배선: " + pr)
        if probs:
            print(u"  ⇒ `%s` 의 네 고리(무른 설치 · 설치 초록일 때만 스모크 · 스모크가 빨갛지 않으면 배포 · 끝에서 다시 빨강)를 되살려라(T552 ⓑ)." % WF_PATH)
    try:
        payload = _api_json('https://api.github.com/repos/%s/actions/workflows/%s/runs?per_page=20'
                            % (API_REPO, WORKFLOW))
        runs = payload.get('workflow_runs', [])
    except Exception as e:
        print(u"✓ check_webgl_build: API 를 못 불렀다(%s) — 조용히 건너뛴다" % type(e).__name__)
        return 0
    run = latest_main_run(runs)
    if run is None:
        print(u"✓ check_webgl_build: 완료된 main 런이 없다 — 할 말이 없다")
        return 0
    jobs = []
    try:
        jp = _api_json('https://api.github.com/repos/%s/actions/runs/%s/jobs'
                       % (API_REPO, run.get('id')))
        jobs = jp.get('jobs', [])
    except Exception:
        jobs = []
    out = lines_for(run, jobs)
    if not out:
        print(u"✓ check_webgl_build: 최근 main 런 #%s(%s) — 초록" % (run.get('run_number'), str(run.get('head_sha') or '')[:7]))
        return 0
    for line in out:
        print(line)
    print(u"✓ check_webgl_build: 빨간 런 하나를 알렸다(보고 전용 · rc 0)")
    return 0


# ───────────────────────── 자기 검사 ─────────────────────────

def _run(num, concl, sha='abc1234567', branch='main', status='completed', when='2026-11-28T23:31:00Z'):
    return {'run_number': num, 'conclusion': concl, 'head_sha': sha, 'head_branch': branch,
            'status': status, 'created_at': when, 'id': 1000 + num}


def _job(name, steps):
    return {'name': name, 'steps': [{'name': n, 'conclusion': c} for n, c in steps]}


def self_test():
    rows = []

    def ok(cond, label):
        rows.append((bool(cond), label))

    # ⓐ 초록 런에는 아무 말도 안 한다
    ok(lines_for(_run(9, 'success'), [_job('build-webgl', [('x', 'success')])]) == [],
       u"초록 런 → 한 줄도 안 찍는다")

    # ⓑ 실측 꼴(런 46201986357): 굽기 초록 · 설치 빨강 · 스모크·배포 건너뜀
    real = [_job(u'build-webgl', [
        (u'Run game-ci/unity-builder@v4', 'success'),
        (u'Run actions/setup-node@v4', 'success'),
        (u'Playwright Chromium', 'failure'),
        (u'WebGL 배포 스모크 (tools/webgl_smoke.js)', 'skipped'),
        (u'Run actions/upload-artifact@v4', 'success'),
        (u'gh-pages 로 배포 (Settings → Pages …)', 'skipped'),
    ])]
    out = lines_for(_run(42, 'failure', sha='421a7a4fdeadbeef'), real)
    ok(out and out[0].startswith(u"✗ build-webgl failure"), u"빨간 런 → 첫 줄이 ✗ 로 선다")
    ok(out and u"#42" in out[0] and u"421a7a4" in out[0] and u"2026-11-28T23:31" in out[0],
       u"첫 줄에 **런 번호 · 커밋 7자리 · 때**가 다 있다(판정 ⓐ)")
    ok(out and u"Playwright Chromium" in out[0], u"첫 줄에 **빨간 칸 이름**이 있다")
    body = u"\n".join(out)
    ok(u"굽기는 초록인데 배포가 안 갔다" in body, u"굽기 ✓ ↔ 배포 ✗ 를 따로 알린다(이 절이 아픈 까닭)")
    ok(u"돌지도 못했다" in body, u"스모크가 **건너뛴** 것과 «돌아서 빨간» 것을 가른다(T26 계약을 안 흔든다)")
    ok(u"막지 않는다" in body, u"보고 전용임을 제 입으로 적는다")

    # ⓒ 굽기가 빨간 런에는 «굽기는 초록인데» 를 적지 않는다(엉뚱한 위로를 안 한다)
    broke = [_job(u'build-webgl', [
        (u'Run game-ci/unity-builder@v4', 'failure'),
        (u'gh-pages 로 배포', 'skipped'),
    ])]
    body2 = u"\n".join(lines_for(_run(43, 'failure'), broke))
    ok(u"굽기는 초록인데" not in body2, u"굽기가 빨간 런에는 그 줄을 안 적는다")
    ok(u"unity-builder" in body2, u"그때는 빨간 칸으로 굽기를 짚는다")

    # ⓓ 잡 목록을 못 불러도 빈손으로 안 끝난다
    body3 = u"\n".join(lines_for(_run(44, 'failure'), []))
    ok(u"빨간 칸을 못 찾았다" in body3, u"잡 목록이 없으면 그 사실을 적는다(조용히 초록인 척하지 않는다)")

    # ⓔ main 아닌 런·안 끝난 런은 고르지 않는다
    runs = [_run(1, 'success'), _run(2, 'failure', branch='gh-pages'), _run(3, None, status='in_progress')]
    picked = latest_main_run(runs)
    ok(picked is not None and picked.get('run_number') == 1, u"main 이고 **완료된** 런만 고른다")
    ok(latest_main_run([]) is None, u"런이 없으면 None")
    runs2 = [_run(7, 'failure'), _run(9, 'success'), _run(8, 'failure')]
    ok(latest_main_run(runs2).get('run_number') == 9, u"런 **번호**가 가장 큰 것을 고른다(목록 차례에 안 매인다)")

    # ⓕ cancelled 도 말한다(결말 없음이 아니다)
    body4 = u"\n".join(lines_for(_run(45, 'cancelled'), real))
    ok(u"✗ build-webgl cancelled" in body4, u"취소된 런도 한 줄 적는다(대기 줄에서 갈아치워진 갈래)")

    # ⓖ 배선 눈 — 실물 워크플로로 «산 배선» 을 확인하고, 네 고리를 하나씩 **일부러 끊어** 본다(고장 주입).
    if os.path.exists(WF_PATH):
        wf = io.open(WF_PATH, encoding='utf-8').read()
        ok(wiring_problems(wf) == [], u"실물 워크플로의 배선 네 고리가 산다")
        inj = [
            (wf.replace('        continue-on-error: true\n', '', 1), u'continue-on-error', u"설치 칸의 `continue-on-error` 를 걷으면 걸린다"),
            (wf.replace("        if: steps.pw.outcome == 'success'\n", '', 1), u'스모크 칸이', u"스모크의 «설치가 초록일 때만» 고리를 끊으면 걸린다"),
            (wf.replace("if: steps.smoke.outcome != 'failure'", "if: steps.smoke.outcome == 'success'", 1), u'돌지도 못한 것', u"배포를 `== 'success'` 로 조이면 걸린다(«돌지도 못한 것» 까지 막힌다)"),
            (wf.replace("        if: steps.pw.outcome == 'failure'\n", '        if: false\n', 1), u'다시 빨강으로 닫는 칸', u"끝에서 빨강으로 닫는 칸을 끊으면 걸린다"),
            (wf.replace('      - name: Playwright Chromium\n', '      - name: Browser Setup\n', 1), u'칸이 없다', u"설치 칸 이름이 바뀌면 «바늘도 고쳐라» 로 말한다"),
        ]
        for text, needle, label in inj:
            got = u" ".join(wiring_problems(text))
            ok(needle in got, label + (u" — 지금: " + (got[:60] or u'아무 말도 안 했다')))

    bad = [l for okk, l in rows if not okk]
    for okk, l in rows:
        print((u"  ✓ " if okk else u"  ✗ ") + l)
    print((u"✓" if not bad else u"✗") + u" check_webgl_build --self-test: %d칸 중 %d 통과" % (len(rows), len(rows) - len(bad)))
    return 0 if not bad else 1


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
