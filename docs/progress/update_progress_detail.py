"""从当前验收清单生成可复核的计数及70项完整进度；不修改验收状态。"""
import csv
import hashlib
from collections import Counter
from datetime import datetime
from pathlib import Path


def main():
    progress = Path(__file__).resolve().parent
    source = progress / 'CURRENT-ACCEPTANCE.csv'
    with source.open(encoding='utf-8-sig', newline='') as stream:
        rows = list(csv.DictReader(stream))
    assert len(rows) == len({row['Id'] for row in rows}) == 70
    ordinary = {'protocol', 'live', 'window', 'physical'}
    allowed_gates = ordinary | {'prohibited', 'final'}

    def status(row):
        gates = set(filter(None, row['Gates'].split(';')))
        assert gates <= allowed_gates, f"Unknown gates: {row['Id']} {gates}"
        if row['Id'] == 'GPU-01':
            # MUX功能本身禁测；不能因没有普通待验门而误计闭合。
            assert 'prohibited' in gates and not gates & ordinary
            return '禁测未验'
        if gates & ordinary:
            return '未闭合'
        assert gates, f"Empty gates require explicit completion review: {row['Id']}"
        return '测点闭合'

    counts = Counter(status(row) for row in rows)
    pages = list(dict.fromkeys(row['Page'] for row in rows))
    lines = [
        '# 全项目逐项进度与固定分母', '',
        f'生成：{datetime.now().astimezone().isoformat(timespec="seconds")}；当前阶段4/7，实机V35。',
        f'来源：[CURRENT-ACCEPTANCE.csv](CURRENT-ACCEPTANCE.csv)，SHA256 `{hashlib.sha256(source.read_bytes()).hexdigest().upper()}`。', '',
        f'已有功能测点闭合 **{counts["测点闭合"]}/70**；普通功能待验 **{counts["未闭合"]}/70**；禁测未验 **{counts["禁测未验"]}/70**。三类互斥、合计70。', '',
        '“测点闭合”只表示清单未剩protocol/live/window/physical门，且不是GPU-01禁测例外；不表示完整功能、全范围稳定性、最终候选或用户验收完成。CPU-21仅首核编辑点及八核保持有证，不扩为其余七核逐核已验。', '',
        '完整功能最终签收：**0/70**，70/70尚未最终结案；不得据上述23项或测试通过数宣称可安装/发布。禁测项不转为用户必测任务。', '',
        '| 页面 | 已有测点闭合/总数 | 普通待验/总数 | 禁测未验/总数 |',
        '|---|---:|---:|---:|',
    ]
    for page in pages:
        group = [row for row in rows if row['Page'] == page]
        count = Counter(status(row) for row in group)
        total = len(group)
        lines.append(f'| {page} | {count["测点闭合"]}/{total} | {count["未闭合"]}/{total} | {count["禁测未验"]}/{total} |')

    lines += [
        '', '## 当前细分工作单元', '',
        '以下计数限于已列出的21个小步骤，不是完整阶段4或全项目的分母；不同单元的证据可覆盖同一功能，不能加到70项里。“部分”不计完成。当前合计14/21完成、7/21未完成，其中2项部分完成。', '',
        '| 单元 | 已完成/总数 | 全部已完成步骤 | 全部未完成步骤 |',
        '|---|---:|---|---|',
        '| H07 混合恢复软件合同 | 5/5 | a归并旧覆盖；b核清NativeMode调用边界；c补丢确认窗口；d跨服务防回放；e冻结证据/核保护文件 | 本单元软件步骤无剩余；真实provider写前WAL、独立lease重建及实机效果不由此证明，仍按功能清单保留 |',
        '| H08 在线准入及逐槽实机 | 2/6 | a原会话/入口前检；b0单次getter无控制副作用边界 | b1完整fresh快照部分完成（mode/CO/OEM缺读）；b2生产部分基准捕获部分完成（实际返回null，未捕获成功）；b3合法在线入口待；c逐槽/子档效果与立即恢复待 |',
        '| CPU08 预设BIOS意图收尾 | 5/6 | S0根因/合同；S1最小修复；S2生产保存/重开/命令验证；S3普通离线实窗；S4真实控件保存与跨进程重开 | S5最终冻结候选必要回归待。S5来自既有最终回归待项，本次仅补显式编号，不新增功能范围 |',
        '| F 风扇共享协议前置 | 2/4 | F01来源覆盖补审；F02 selector流程核对 | F03运行时映射解释待；F04实际目标效果及恢复待。检索完成不表示协议已解决 |',
        '', 'H01～H06既有工作及边界继续沿用[阶段4子任务台账](STAGE4-SUBTASKS.md)，不纳入上述“当前21步骤”分母，不重复执行。H09最终整页/跨页与用户验收未完成。', '',
        '计数依据：H07完成限软件审查/隔离范围；H08缺mode导致失败的捕获不能计成功；CPU08-S4为离线fixture控件证据；F01/F02为静态审查证据。详细报告分别见[H07](../verification/2026-10-24-compound-fan-confirmation.md)、[H08](../verification/2026-10-24-v35-partial-capture.md)、[CPU08](../verification/2026-10-24-curve-preset-gui-roundtrip.md)、[F](../verification/2026-10-24-v35-mapping-review.md)。', '',
        '## 全部70项：已证与未完成', '',
        '按页面完整列出，不只列本轮发生变化的条目。已证栏保留原记录日期与适用范围；历史“未写入”须与其后实际验收记录一起阅读。所有条目的最终签收仍待。', '',
    ]

    def cell(value):
        return value.replace('|', '\\|').replace('\r', '').replace('\n', '<br>')

    for page in pages:
        lines += [f'### {page}', '', '| ID / 功能 | 当前分类 | 已完成／已证内容 | 未完成内容 | 下一步 |', '|---|---|---|---|---|']
        for row in rows:
            if row['Page'] != page:
                continue
            values = [f"{row['Id']} {row['Feature']}", status(row), row['ProvenScope'], row['Remaining'], row['NextAction']]
            lines.append('| ' + ' | '.join(cell(value) for value in values) + ' |')
        lines.append('')
    lines += ['## 更新约束', '', '每次正式项目汇报前运行 `python docs/progress/update_progress_detail.py`，核对CSV日期与证据适用性。此脚本只汇总既有状态，不自动判定实机或用户验收通过。功能总分母70保持；新增/删除/拆分必须注明理由并更新源清单。本报告21个工作步骤的分母只随明确任务变动更新，不拿新增测试方法凑完成率。', '']
    (progress / 'PROGRESS-DETAIL.md').write_text('\n'.join(lines), encoding='utf-8')
    print(f'PASS: 70 unique IDs; closed={counts["测点闭合"]}, open={counts["未闭合"]}, prohibited={counts["禁测未验"]}; current steps=14/21; final accepted=0/70')


if __name__ == '__main__':
    main()
