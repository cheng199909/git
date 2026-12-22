# -*- coding: utf-8 -*-
"""Generate the switchable SF6 factory inspection workbook."""
from openpyxl import Workbook
from openpyxl.styles import (
    Alignment, Border, Font, PatternFill, Protection, Side,
)
from openpyxl.chart.shapes import GraphicalProperties
from openpyxl.formatting.rule import FormulaRule, CellIsRule
from openpyxl.chart.legend import Legend
from openpyxl.utils import get_column_letter
from openpyxl.workbook.defined_name import DefinedName
from openpyxl.worksheet.datavalidation import DataValidation
from openpyxl.chart.marker import Marker
from openpyxl.formatting.rule import Rule
from openpyxl.styles.differential import DifferentialStyle
from openpyxl.worksheet.page import PageMargins
from openpyxl.chart.series import SeriesLabel
from openpyxl.worksheet.formula import ArrayFormula
from openpyxl.comments import Comment
from openpyxl.utils.cell import absolute_coordinate
from openpyxl.worksheet.pagebreak import Break
from openpyxl.chart.label import DataLabelList
from openpyxl.drawing.spreadsheet_drawing import AbsoluteAnchor
from openpyxl.drawing.xdr import XDRPoint2D, XDRPositiveSize2D
from openpyxl.utils.units import pixels_to_EMU, cm_to_EMU
from openpyxl.chart.layout import Layout, ManualLayout
from openpyxl.worksheet.views import SheetView
from openpyxl.chart.shapes import GraphicalProperties
from openpyxl.drawing.line import LineProperties
from openpyxl.chart.shapes import GraphicalProperties
from copy import copy
import os

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   "红外传感器出厂检验报告模板.xlsx")

# colours
NAVY = "1B2834"
TEAL = "1F6F8B"
GOLD = "C5922C"
PALE = "F4F7F8"
PALE2 = "E8F1F5"
YELLOW = "FFF4CC"
GREEN = "E5F4EA"
RED = "F8E0E0"
GRAY = "EEF1F3"
WHITE = "FFFFFF"
LINE = "B7C3CC"
ORANGE = "F4E4C8"

thin = Border(
    left=Side(style="thin", color=LINE),
    right=Side(style="thin", color=LINE),
    top=Side(style="thin", color=LINE),
    bottom=Side(style="thin", color=LINE),
)
thick_bottom = Border(
    left=Side(style="thin", color=LINE),
    right=Side(style="thin", color=LINE),
    top=Side(style="thin", color=LINE),
    bottom=Side(style="medium", color=NAVY),
)

fill_navy = PatternFill("solid", fgColor=NAVY)
fill_teal = PatternFill("solid", fgColor=TEAL)
fill_pale = PatternFill("solid", fgColor=PALE)
fill_pale2 = PatternFill("solid", fgColor=PALE2)
fill_yellow = PatternFill("solid", fgColor=YELLOW)
fill_green = PatternFill("solid", fgColor=GREEN)
fill_red = PatternFill("solid", fgColor=RED)
fill_gray = PatternFill("solid", fgColor=GRAY)
fill_white = PatternFill("solid", fgColor=WHITE)
fill_orange = PatternFill("solid", fgColor=ORANGE)
fill_gold = PatternFill("solid", fgColor=GOLD)

font_title = Font(name="微软雅黑", size=18, bold=True, color=WHITE)
font_head = Font(name="微软雅黑", size=10, bold=True, color=WHITE)
font_sec = Font(name="微软雅黑", size=11, bold=True, color=WHITE)
font_label = Font(name="微软雅黑", size=9, bold=True, color=NAVY)
font_text = Font(name="微软雅黑", size=9, color="243038")
font_small = Font(name="微软雅黑", size=8, color="5B6B75")
font_in = Font(name="微软雅黑", size=9, color="1A1A1A")
font_link = Font(name="微软雅黑", size=9, color=TEAL)

center = Alignment(horizontal="center", vertical="center", wrap_text=True)
left = Alignment(horizontal="left", vertical="center", wrap_text=True)
right = Alignment(horizontal="right", vertical="center", wrap_text=True)

MODELS = [
    # code, name, cavity, fs, lod, t90, drift10, rpt_gas, t90_gas, span_gas
    ("S46", "短/双量程 46mm", 46, 1000, 1.0, 2.0, 3.0, 500, 500, 1000),
    ("M126", "中/双量程 126mm", 126, 1000, 0.5, 1.0, 3.0, 500, 500, 1000),
    ("L50", "长/单量程 50ppm", 182, 50, 0.3, 2.0, 1.0, 25, 25, 50),
    ("L1000", "长/双量程 182mm", 182, 1000, 0.3, 2.0, 3.0, 500, 500, 1000),
]

# accuracy / precision bands: model, lo, hi, acc, prec
BANDS = [
    ("S46", 0, 100, 1.5, 1.0),
    ("S46", 100, 500, 10.0, 1.5),
    ("S46", 500, 1000, 10.0, 3.0),
    ("M126", 0, 100, 1.0, 0.4),
    ("M126", 100, 500, 10.0, 1.5),
    ("M126", 500, 1000, 10.0, 5.0),
    ("L50", 0, 50, 1.0, 0.3),
    ("L1000", 0, 100, 1.0, 0.3),
    ("L1000", 100, 500, 1.0, 2.0),
    ("L1000", 500, 1000, 1.0, 1.5),
]

GASES = {
    "S46": [0, 20, 50, 100, 200, 500, 750, 1000],
    "M126": [0, 20, 50, 100, 200, 500, 750, 1000],
    "L50": [0, 0.5, 1, 10, 20, 30, 40, 50],
    "L1000": [0, 20, 50, 100, 200, 500, 750, 1000],
}


def apply_range(ws, cells, fill=None, font=None, align=None, border=None, fmt=None):
    for addr in cells:
        c = ws[addr]
        if fill is not None:
            c.fill = fill
        if font is not None:
            c.font = font
        if align is not None:
            c.alignment = align
        if border is not None:
            c.border = border
        if fmt is not None:
            c.number_format = fmt


def paint(cell, value=None, fill=None, font=None, align=None, border=thin, fmt=None, comment=None):
    if value is not None:
        cell.value = value
    if fill is not None:
        cell.fill = fill
    if font is not None:
        cell.font = font
    if align is not None:
        cell.alignment = align
    if border is not None:
        cell.border = border
    if fmt is not None:
        cell.number_format = fmt
    if comment is not None:
        cell.comment = Comment(comment, "SF6")


def merge(ws, rng, value=None, fill=None, font=None, align=None, border=thin):
    ws.merge_cells(rng)
    cell = ws[rng.split(":")[0]]
    paint(cell, value, fill, font, align, border)
    # paint siblings so borders show
    start, end = rng.split(":")
    from openpyxl.utils import range_boundaries
    min_c, min_r, max_c, max_r = range_boundaries(rng)
    for r in range(min_r, max_r + 1):
        for c in range(min_c, max_c + 1):
            ws.cell(r, c).border = border
            if fill is not None:
                ws.cell(r, c).fill = fill
            if align is not None:
                ws.cell(r, c).alignment = align
    return cell


def set_widths(ws, widths):
    for col, w in widths.items():
        ws.column_dimensions[col].width = w


def page_setup(ws, landscape=False, fit_h=1, title="SF6 红外传感器出厂检验报告"):
    ws.page_setup.orientation = "landscape" if landscape else "portrait"
    ws.page_setup.paperSize = ws.PAPERSIZE_A4
    ws.page_setup.fitToPage = True
    ws.page_setup.fitToWidth = 1
    ws.page_setup.fitToHeight = fit_h
    ws.page_setup.horizontalCentered = True
    ws.page_margins = PageMargins(left=0.4, right=0.4, top=0.5, bottom=0.5, header=0.2, footer=0.2)
    ws.sheet_properties.pageSetUpPr.fitToPage = True
    ws.oddHeader.left.text = title
    ws.oddFooter.left.text = "黄色格子填写    灰色格子自动计算"
    ws.oddFooter.right.text = "第 &P 页 / 共 &N 页"
    ws.print_options.horizontalCentered = True
    ws.sheet_view.showGridLines = False
    ws.sheet_view.zoomScale = 110
    ws.page_setup.horizontalDpi = 300
    ws.page_setup.verticalDpi = 300
    ws.sheet_properties.tabColor = TEAL


def add_pass_fail(ws, rng):
    ws.conditional_formatting.add(rng, FormulaRule(
        formula=['ISNUMBER(SEARCH("合格",%s))' % rng.split(":")[0]],
        fill=fill_green,
        font=Font(name="微软雅黑", size=9, bold=True, color="1B7A3A"),
    ))
    ws.conditional_formatting.add(rng, FormulaRule(
        formula=['ISNUMBER(SEARCH("不合格",%s))' % rng.split(":")[0]],
        fill=fill_red,
        font=Font(name="微软雅黑", size=9, bold=True, color="A32020"),
    ))


def build_std(wb):
    ws = wb.active
    ws.title = "判定标准"
    page_setup(ws, landscape=True, fit_h=1, title="判定标准")
    set_widths(ws, {
        "A": 14, "B": 22, "C": 12, "D": 12, "E": 12, "F": 12,
        "G": 16, "H": 14, "I": 14, "J": 12, "K": 18, "L": 18, "M": 42,
    })
    merge(ws, "A1:M1", "判定标准（四款型号，报告页按下拉切换）", fill_navy, font_title, center)
    ws.row_dimensions[1].height = 28

    headers = ["型号代码", "型号名称", "光腔 mm", "量程 ppm", "测量下限 ppm",
               "T90 限 s", "温漂附加 ppm/10℃", "重复性气 ppm", "响应气 ppm", "满度气 ppm"]
    for i, h in enumerate(headers, 1):
        paint(ws.cell(2, i), h, fill_teal, font_head, center)
    for r, m in enumerate(MODELS, 3):
        for c, v in enumerate(m, 1):
            paint(ws.cell(r, c), v, fill_pale if r % 2 == 0 else fill_white, font_text, center)
        ws.row_dimensions[r].height = 20

    merge(ws, "A8:E8", "准确度 / 精度分段（示值误差按准确度，重复性按精度）", fill_navy, font_sec, left)
    for i, h in enumerate(["型号代码", "浓度下限 ppm", "浓度上限 ppm", "准确度限 ppm", "精度限 ppm"], 1):
        paint(ws.cell(9, i), h, fill_teal, font_head, center)
    for r, b in enumerate(BANDS, 10):
        for c, v in enumerate(b, 1):
            paint(ws.cell(r, c), v, fill_white, font_text, center,
                  fmt="0.0" if c >= 4 else ("0" if c > 1 else None))
        # keep model code text
        ws.cell(r, 1).number_format = "@"

    merge(ws, "A21:I21", "示值误差预置浓度档（ppm）", fill_navy, font_sec, left)
    paint(ws.cell(22, 1), "型号代码", fill_teal, font_head, center)
    for i in range(8):
        paint(ws.cell(22, 2 + i), "档%d" % (i + 1), fill_teal, font_head, center)
    for r, m in enumerate(MODELS, 23):
        paint(ws.cell(r, 1), m[0], fill_pale, font_text, center)
        for i, g in enumerate(GASES[m[0]]):
            paint(ws.cell(r, 2 + i), g, fill_white, font_text, center, fmt="0.0")

    merge(ws, "A28:M28", "算法与填写约定", fill_navy, font_sec, left)
    notes = [
        "1. 测量值一律用探头 000A 浓度，单位 ppm。上位机自己算的 C 不作出厂读数。",
        "2. 示值误差：每档 3 次，平均值减标气为绝对误差；|绝对误差| ≤ 该浓度段准确度限为合格。相对误差 %FS = 绝对误差 / 量程 × 100。",
        "3. 重复性：同一档 6 次。重复性 % = 样本标准差 / 平均值 × 100。判定用标准差 ≤ 该浓度段精度限。平均值为 0 时百分比留空，只看标准差。",
        "4. 稳定性：零气、满度各 3 次。漂移误差 %FS = (最大值 − 最小值) / 量程 × 100。",
        "5. 零点漂移同时给出两种算法：相对起点的最大偏离 = MAX(|最大−起点|, |最小−起点|)；终点减起点 = 终点 − 起点。3 min、30 min 都算。",
        "6. 响应时间：零气切到响应气后，浓度升到阶跃幅度 90% 的时间，做 3 次，平均值 ≤ T90 限。",
        "7. 温漂：零气、满度在 25 / 35 / 45 ℃。每 10 ℃ 漂移 = |该温度平均 − 25 ℃ 平均| / (|T−25| / 10)。≤ 温漂附加为合格。本次不做温漂时本页判定为未做，不挡主报告。",
        "8. 长/双量程规格原文第一档精度写成「0～500 ppm ≤ ±0.3 ppm」，与下一行「100～500」重叠。本表判定按 0～100 用 ±0.3 ppm。",
        "9. 黄色格子手填或由上位机写入。灰色格子不要改公式。DAC 列已取消。外观、结论仍可人工改。",
        "10. 短/双量程 0～100 ppm 准确度规格写作 ≤ 1.5 ppm，按 1.5 ppm 判定。",
    ]
    for i, t in enumerate(notes):
        rr = 29 + i
        merge(ws, "A%d:M%d" % (rr, rr), t, fill_pale if i % 2 == 0 else fill_white, font_text, left)
        ws.row_dimensions[rr].height = 20

    ws.auto_filter.ref = "A2:J6"
    ws.freeze_panes = "A3"
    ws.print_title_rows = "1:2"
    ws.oddHeader.left.text = "判定标准"
    return ws


def build_raw(wb):
    ws = wb.create_sheet("原始记录")
    page_setup(ws, landscape=True, fit_h=0, title="原始记录")
    ws.page_setup.fitToHeight = 0
    set_widths(ws, {
        "A": 8, "B": 14, "C": 12, "D": 8, "E": 20, "F": 10,
        "G": 12, "H": 12, "I": 12, "J": 12, "K": 10, "L": 28,
    })
    merge(ws, "A1:L1", "原始记录（上位机按行写入，出厂页公式可对照）", fill_navy, font_title, center)
    ws.row_dimensions[1].height = 28
    headers = ["序号", "项目", "标气 ppm", "次数", "时间", "温度 ℃",
               "浓度 000A", "SIG 0068", "REF 0067", "FA", "T90 s", "备注"]
    for i, h in enumerate(headers, 1):
        paint(ws.cell(2, i), h, fill_teal, font_head, center)
    # 8 gases * 3 + 6 repeat + 6 stability + 3 T90 + FA0/FAspan + drift placeholders
    items = []
    for i in range(1, 9):
        for k in range(1, 4):
            items.append(("示值误差", i, k, "档序号见出厂页"))
    for k in range(1, 7):
        items.append(("重复性", "", k, ""))
    for gas_name, n in (("稳定性零气", 3), ("稳定性满度", 3)):
        for k in range(1, n + 1):
            items.append((gas_name, "", k, ""))
    for k in range(1, 4):
        items.append(("响应时间", "", k, "填写 T90"))
    items.append(("FA0", 0, 1, "SIG/REF"))
    items.append(("FAspan", "", 1, "SIG/REF"))
    items.append(("零点漂移", 0, 1, "起点/3min/30min 见出厂页"))
    for t in (25, 35, 45):
        for gname in ("温漂零气", "温漂满度"):
            for k in range(1, 4):
                items.append((gname, t, k, "标气列此处为温度℃"))

    for i, (proj, gas, nth, note) in enumerate(items, 1):
        r = 2 + i
        paint(ws.cell(r, 1), i, fill_gray, font_text, center)
        paint(ws.cell(r, 2), proj, fill_pale, font_text, center)
        paint(ws.cell(r, 3), gas if gas != "" else None, fill_yellow, font_in, center, fmt="0.0")
        paint(ws.cell(r, 4), nth, fill_pale, font_text, center)
        for c in range(5, 12):
            fmt = "0.00" if c in (6, 7, 11) else ("0.000000" if c == 10 else ("0.0" if c in (8, 9) else None))
            paint(ws.cell(r, c), None, fill_yellow, font_in, center, fmt=fmt)
        paint(ws.cell(r, 12), note, fill_white, font_small, left)
        ws.row_dimensions[r].height = 18
    last = 2 + len(items)
    ws.freeze_panes = "A3"
    ws.auto_filter.ref = "A2:L%d" % last
    ws.print_title_rows = "1:2"
    ws.auto_filter.ref = "A2:L%d" % last
    return ws


def build_drift(wb):
    ws = wb.create_sheet("温漂")
    page_setup(ws, landscape=True, fit_h=1, title="温漂试验")
    set_widths(ws, {
        "A": 14, "B": 12, "C": 11, "D": 11, "E": 11, "F": 12,
        "G": 12, "H": 14, "I": 14, "J": 12, "K": 12, "L": 28,
    })
    merge(ws, "A1:L1", "温漂试验页", fill_navy, font_title, center)
    ws.row_dimensions[1].height = 28

    paint(ws["A2"], "本次温漂", fill_pale2, font_label, center)
    paint(ws["B2"], "=出厂检验报告!C6", fill_gray, font_text, center)
    paint(ws["C2"], "型号", fill_pale2, font_label, center)
    paint(ws["D2"], "=出厂检验报告!C4", fill_gray, font_text, center)
    merge(ws, "E2:F2", "量程 ppm", fill_pale2, font_label, center)
    paint(ws["G2"], "=出厂检验报告!G4", fill_gray, font_text, center, fmt="0")
    merge(ws, "H2:I2", "温漂附加 ppm/10℃", fill_pale2, font_label, center)
    paint(ws["J2"], '=IF(出厂检验报告!C4="","",INDEX(判定标准!$G$3:$G$6,MATCH(出厂检验报告!C4,判定标准!$B$3:$B$6,0)))',
          fill_gray, font_text, center, fmt="0.0")
    paint(ws["K2"], "检验温度 ℃", fill_pale2, font_label, center)
    paint(ws["L2"], "=出厂检验报告!G5", fill_gray, font_text, center, fmt="0.00")

    merge(ws, "A3:L3",
          "每 10 ℃ 漂移 = |该温度平均 − 25 ℃ 平均| / (|T−25| / 10)。不超过「温漂附加」为合格。本次温漂选「否」时，本页判定为未做。",
          fill_orange, font_small, left)
    ws.row_dimensions[3].height = 22

    # two blocks: zero gas and span gas
    def block(title, start_row, span=False):
        merge(ws, "A%d:L%d" % (start_row, start_row), title, fill_teal, font_sec, left)
        headers = ["温度 ℃", "第1次", "第2次", "第3次", "平均 ppm", "相对 25℃",
                   "每 10℃ 漂移", "允许附加", "判定", "温度实测 ℃", "备注"]
        # columns A-K, L leftover
        for i, h in enumerate(headers, 1):
            paint(ws.cell(start_row + 1, i), h, fill_pale2, font_label, center)
        temps = [25, 35, 45]
        for i, t in enumerate(temps):
            r = start_row + 2 + i
            paint(ws.cell(r, 1), t, fill_gray, font_text, center, fmt="0")
            for c in range(2, 5):
                paint(ws.cell(r, c), None, fill_yellow, font_in, center, fmt="0.00")
            paint(ws.cell(r, 5), '=IF(COUNT(B{0}:D{0})=0,"",AVERAGE(B{0}:D{0}))'.format(r),
                  fill_gray, font_text, center, fmt="0.00")
            if t == 25:
                paint(ws.cell(r, 6), "—", fill_gray, font_text, center)
                paint(ws.cell(r, 7), "—", fill_gray, font_text, center)
                paint(ws.cell(r, 8), "—", fill_gray, font_text, center)
                paint(ws.cell(r, 9), '=IF($B$2="否","未做",IF(E{0}="","", "基准"))'.format(r),
                      fill_gray, font_text, center)
            else:
                base = start_row + 2  # 25 C row
                paint(ws.cell(r, 6), '=IF(OR(E{0}="",E{1}=""),"",E{0}-E{1})'.format(r, base),
                      fill_gray, font_text, center, fmt="0.00")
                paint(ws.cell(r, 7),
                      '=IF(OR(E{0}="",E{1}=""),"",ABS(E{0}-E{1})/(ABS(A{0}-A{1})/10))'.format(r, base),
                      fill_gray, font_text, center, fmt="0.00")
                paint(ws.cell(r, 8),
                      '=IF($J$2="","",$J$2)',
                      fill_gray, font_text, center, fmt="0.00")
                paint(ws.cell(r, 9),
                      '=IF($B$2="否","未做",IF(G{0}="","",IF(G{0}<=H{0},"合格","不合格")))'.format(r),
                      fill_gray, font_text, center)
            paint(ws.cell(r, 10), None, fill_yellow, font_in, center, fmt="0.00")
            paint(ws.cell(r, 11), None, fill_yellow, font_in, left)
            ws.row_dimensions[r].height = 20
        # summary
        rs = start_row + 5
        merge(ws, "A%d:D%d" % (rs, rs), "本段结论", fill_pale2, font_label, center)
        paint(ws.cell(rs, 5),
              '=IF($B$2="否","未做",IF(COUNT(E{0}:E{1})<3,"",IF(COUNTIF(I{2}:I{1},"不合格")>0,"不合格","合格")))'.format(
                  start_row + 2, start_row + 4, start_row + 3),
              fill_gray, font_label, center)
        add_pass_fail(ws, "E%d" % rs)
        add_pass_fail(ws, "I%d:I%d" % (start_row + 3, start_row + 4))
        return rs

    z = block("零气", 5, False)
    s = block("满度气（量程点）", 12, True)

    merge(ws, "A19:D19", "温漂页总结论", fill_navy, font_sec, center)
    paint(ws["E19"],
          '=IF(B2="否","未做",IF(OR(E10="",E17=""),"",IF(OR(E10="不合格",E17="不合格"),"不合格","合格")))',
          fill_gray, font_label, center)
    add_pass_fail(ws, "E19")
    merge(ws, "F19:L19", "零气、满度都合格才算温漂合格。未做温漂时主报告不引用本页。", fill_pale, font_small, left)

    merge(ws, "A21:L21",
          "填写说明：第1～3次填 000A 浓度。温度实测填该档探头温度。满度气用当前型号量程点。黄色为填写格。",
          fill_orange, font_small, left)
    ws.row_dimensions[2].height = 20
    ws.freeze_panes = "A5"
    return ws


def build_report(wb):
    ws = wb.create_sheet("出厂检验报告", 0)
    page_setup(ws, landscape=False, fit_h=2, title="SF6 红外传感器出厂检验报告")
    # columns A-J
    set_widths(ws, {
        "A": 12, "B": 13, "C": 11, "D": 10, "E": 10, "F": 10,
        "G": 11, "H": 11, "I": 11, "J": 12,
    })

    merge(ws, "A1:J1", "SF6 红外传感器出厂检验报告", fill_navy, font_title, center)
    ws.row_dimensions[1].height = 30
    merge(ws, "A2:J2", "文档号", fill_pale, font_label, left)
    paint(ws["C2"], None, fill_yellow, font_in, left)
    merge(ws, "C2:J2", None, fill_yellow, font_in, left)
    ws["C2"].fill = fill_yellow

    # header fields
    labels = [
        (3, "A", "型号", "C", None),
        (3, "E", "PN", "F", None),
        (3, "H", "SN", "I", None),
        (4, "A", "量程 ppm", "C", None),
        (4, "E", "光腔 mm", "F", None),
        (4, "H", "探头地址", "I", None),
        (5, "A", "固件版本", "C", None),
        (5, "E", "检验温度 ℃", "F", None),
        (5, "H", "测量下限", "I", None),
        (6, "A", "本次温漂", "C", "是"),
        (6, "E", "检验人员", "F", None),
        (6, "H", "检验日期", "I", None),
    ]
    # custom header because merges
    def lab(r, c, text):
        paint(ws.cell(r, c), text, fill_pale2, font_label, center)

    def inp(r, c, val=None, fmt=None):
        paint(ws.cell(r, c), val, fill_yellow, font_in, center, fmt=fmt)

    def calc(r, c, formula, fmt=None):
        paint(ws.cell(r, c), formula, fill_gray, font_text, center, fmt=fmt)

    lab(3, 1, "型号")
    merge(ws, "B3:D3", None, fill_yellow, font_in, center)
    inp(3, 2)
    lab(3, 5, "PN")
    inp(3, 6)
    lab(3, 7, "SN")
    merge(ws, "H3:J3", None, fill_yellow, font_in, center)
    inp(3, 8)

    lab(4, 1, "量程 ppm")
    calc(4, 2, '=IF($B$3="","",INDEX(判定标准!$D$3:$D$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))', "0")
    merge(ws, "B4:D4", None, fill_gray, font_text, center)
    ws["B4"].value = '=IF($B$3="","",INDEX(判定标准!$D$3:$D$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))'
    lab(4, 5, "光腔 mm")
    calc(4, 6, '=IF($B$3="","",INDEX(判定标准!$C$3:$C$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))', "0")
    lab(4, 7, "探头地址")
    merge(ws, "H4:J4", None, fill_yellow, font_in, center)
    inp(4, 8)

    lab(5, 1, "固件版本")
    merge(ws, "B5:D5", None, fill_yellow, font_in, center)
    inp(5, 2)
    lab(5, 5, "检验温度 ℃")
    inp(5, 6, fmt="0.00")
    lab(5, 7, "测量下限")
    calc(5, 8, '=IF($B$3="","",INDEX(判定标准!$E$3:$E$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))', "0.0")
    merge(ws, "H5:J5", None, fill_gray, font_text, center)
    ws["H5"].value = '=IF($B$3="","",INDEX(判定标准!$E$3:$E$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))'

    lab(6, 1, "本次温漂")
    inp(6, 2, "是")
    merge(ws, "B6:D6", None, fill_yellow, font_in, center)
    ws["B6"].value = "是"
    lab(6, 5, "检验人员")
    inp(6, 6)
    lab(6, 7, "检验日期")
    merge(ws, "H6:J6", None, fill_yellow, font_in, center)
    inp(6, 8)
    ws["H6"].number_format = "YYYY-MM-DD"

    for r in range(3, 7):
        ws.row_dimensions[r].height = 20

    # named convenience: report uses B3 model, B4 range, B6 drift flag
    # I used C4/C6 in drift sheet by mistake - fix drift to B3/B4/B6/F5
    # Will patch after building.

    # section 外观
    r = 8
    merge(ws, "A8:G8", "1  外观（人工）", fill_teal, font_sec, left)
    merge(ws, "H8:J8", "结果", fill_teal, font_head, center)

    looks = [
        (9, "外观", "外表无明显划伤"),
        (10, "", "装配件和连接件紧密接合，无松动"),
        (11, "", "封头和光路间缝隙小于 0.2 mm"),
    ]
    merge(ws, "A9:A11", "外观", fill_pale, font_label, center)
    for rr, _, txt in looks:
        merge(ws, "B%d:G%d" % (rr, rr), txt, fill_white, font_text, left)
        merge(ws, "H%d:J%d" % (rr, rr), None, fill_yellow, font_in, center)
        inp(rr, 8, "合格")
        ws.row_dimensions[rr].height = 18
    merge(ws, "A12:G12", "外观结论", fill_pale2, font_label, right)
    paint(ws["H12"], '=IF(COUNTIF(H9:H11,"不合格")>0,"不合格",IF(COUNTIF(H9:H11,"合格")=3,"合格",""))',
          fill_gray, font_label, center)
    merge(ws, "H12:J12", None, fill_gray, font_label, center)
    ws["H12"].value = '=IF(COUNTIF(H9:H11,"不合格")>0,"不合格",IF(COUNTIF(H9:H11,"合格")=3,"合格",""))'

    # 2 zero / span
    merge(ws, "A13:J13", "2  零点 / 满度 / 光学零满度", fill_teal, font_sec, left)
    for col, txt in [(1, "项目"), (2, "SIG 0068"), (4, "REF 0067"), (6, "比值 R"), (8, "FA"), (10, "结果")]:
        paint(ws.cell(14, col), txt, fill_pale2, font_label, center)
    merge(ws, "B14:C14", "SIG 0068", fill_pale2, font_label, center)
    merge(ws, "D14:E14", "REF 0067", fill_pale2, font_label, center)
    merge(ws, "F14:G14", "比值 R", fill_pale2, font_label, center)
    merge(ws, "H14:I14", "FA", fill_pale2, font_label, center)
    paint(ws["J14"], "校准", fill_pale2, font_label, center)

    paint(ws["A15"], "FA0 零气", fill_pale, font_label, center)
    merge(ws, "B15:C15", None, fill_yellow, font_in, center)
    inp(15, 2, fmt="0.0")
    merge(ws, "D15:E15", None, fill_yellow, font_in, center)
    inp(15, 4, fmt="0.0")
    merge(ws, "F15:G15", None, fill_gray, font_text, center)
    paint(ws["F15"], '=IF(OR(B15="",D15="",D15=0),"",B15/D15)', fill_gray, font_text, center, fmt="0.000000")
    merge(ws, "H15:I15", None, fill_yellow, font_in, center)
    ws["H15"].value = None
    ws["H15"].fill = fill_yellow
    ws["H15"].font = font_in
    ws["H15"].alignment = center
    ws["H15"].number_format = "0.000000"
    ws["H15"].border = thin
    paint(ws["J15"], None, fill_yellow, font_in, center)
    ws["J15"].value = "合格"

    paint(ws["A16"], "FAspan 满度", fill_pale, font_label, center)
    merge(ws, "B16:C16", None, fill_yellow, font_in, center)
    inp(16, 2, fmt="0.0")
    merge(ws, "D16:E16", None, fill_yellow, font_in, center)
    inp(16, 4, fmt="0.0")
    merge(ws, "F16:G16", None, fill_gray, font_text, center)
    paint(ws["F16"], '=IF(OR(B16="",D16="",D16=0),"",B16/D16)', fill_gray, font_text, center, fmt="0.000000")
    merge(ws, "H16:I16", None, fill_yellow, font_in, center)
    inp(16, 8, fmt="0.000000")
    paint(ws["J16"], "合格", fill_yellow, font_in, center)

    merge(ws, "A17:G17", "零点校准 / 满度校准", fill_pale2, font_label, right)
    paint(ws["H17"], '=IF(OR(J15="不合格",J16="不合格"),"不合格",IF(AND(J15="合格",J16="合格"),"合格",""))',
          fill_gray, font_label, center)
    merge(ws, "H17:J17", None, fill_gray, font_label, center)
    ws["H17"].value = '=IF(OR(J15="不合格",J16="不合格"),"不合格",IF(AND(J15="合格",J16="合格"),"合格",""))'

    # 3 zero drift
    merge(ws, "A18:J18", "3  开机零点漂移（两种算法都保留）", fill_teal, font_sec, left)
    merge(ws, "A19:J19",
          "最大偏离 = MAX(|最大−起点|,|最小−起点|)；终点减起点 = 终点−起点。单位 ppm。",
          fill_orange, font_small, left)
    headers = ["时段", "起点", "终点", "最大", "最小", "最大偏离", "终点−起点", "温度 ℃", "", ""]
    labs = ["起点", "终点", "最大", "最小", "最大偏离", "终点−起点", "温度 ℃"]
    paint(ws["A20"], "时段", fill_pale2, font_label, center)
    for i, t in enumerate(labs, 2):
        paint(ws.cell(20, i), t, fill_pale2, font_label, center)
    merge(ws, "H20:J20", "温度 ℃", fill_pale2, font_label, center)

    def drift_row(rr, name):
        paint(ws.cell(rr, 1), name, fill_pale, font_label, center)
        for c in range(2, 6):
            paint(ws.cell(rr, c), None, fill_yellow, font_in, center, fmt="0.00")
        paint(ws.cell(rr, 6),
              '=IF(OR(B{0}="",D{0}="",E{0}=""),"",MAX(ABS(D{0}-B{0}),ABS(E{0}-B{0})))'.format(rr),
              fill_gray, font_text, center, fmt="0.00")
        paint(ws.cell(rr, 7),
              '=IF(OR(B{0}="",C{0}=""),"",C{0}-B{0})'.format(rr),
              fill_gray, font_text, center, fmt="0.00")
        merge(ws, "H%d:J%d" % (rr, rr), None, fill_yellow, font_in, center)
        paint(ws.cell(rr, 8), None, fill_yellow, font_in, center, fmt="0.00")
        ws.row_dimensions[rr].height = 20

    drift_row(21, "3 min")
    drift_row(22, "30 min")

    # 4 indication error
    merge(ws, "A23:J23", "4  示值误差（每档 3 次，000A）", fill_teal, font_sec, left)
    heads = ["档", "标气 ppm", "第1次", "第2次", "第3次", "平均值", "绝对误差", "相对误差 %FS", "准确度限", "判定"]
    for i, h in enumerate(heads, 1):
        paint(ws.cell(24, i), h, fill_pale2, font_label, center)
    ws.row_dimensions[24].height = 28
    for i in range(8):
        rr = 25 + i
        paint(ws.cell(rr, 1), i + 1, fill_pale, font_text, center)
        # gas from std table row MATCH model
        paint(ws.cell(rr, 2),
              '=IF($B$3="","",INDEX(判定标准!$B$23:$I$26,MATCH(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0)),判定标准!$A$23:$A$26,0),%d))' % (i + 1),
              fill_gray, font_text, center, fmt="0.0")
        for c in range(3, 6):
            paint(ws.cell(rr, c), None, fill_yellow, font_in, center, fmt="0.00")
        paint(ws.cell(rr, 6), '=IF(COUNT(C{0}:E{0})=0,"",AVERAGE(C{0}:E{0}))'.format(rr),
              fill_gray, font_text, center, fmt="0.00")
        paint(ws.cell(rr, 7), '=IF(OR(F{0}="",B{0}=""),"",F{0}-B{0})'.format(rr),
              fill_gray, font_text, center, fmt="0.00")
        paint(ws.cell(rr, 8), '=IF(OR(G{0}="",$B$4="",$B$4=0),"",G{0}/$B$4*100)'.format(rr),
              fill_gray, font_text, center, fmt="0.00")
        # accuracy limit: lookup band. Use nested IFs by model code.
        paint(ws.cell(rr, 9),
              '=IF(OR($B$3="",B{0}=""),"",'
              'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="L50",1,'
              'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="L1000",1,'
              'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="M126",IF(B{0}<=100,1,10),'
              'IF(B{0}<=100,1.5,10)))))'.format(rr),
              fill_gray, font_text, center, fmt="0.0")
        paint(ws.cell(rr, 10),
              '=IF(OR(G{0}="",I{0}=""),"",IF(ABS(G{0})<=I{0},"合格","不合格"))'.format(rr),
              fill_gray, font_text, center)
        ws.row_dimensions[rr].height = 18
    merge(ws, "A33:I33", "示值误差结论", fill_pale2, font_label, right)
    paint(ws["J33"],
          '=IF(COUNTIF(J25:J32,"不合格")>0,"不合格",IF(COUNTIF(J25:J32,"合格")=8,"合格",""))',
          fill_gray, font_label, center)

    # 5 repeatability
    merge(ws, "A34:J34", "5  重复性（6 次，结果用百分比）", fill_teal, font_sec, left)
    paint(ws["A35"], "标气 ppm", fill_pale2, font_label, center)
    paint(ws["B35"],
          '=IF($B$3="","",INDEX(判定标准!$H$3:$H$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))',
          fill_gray, font_text, center, fmt="0.0")
    paint(ws["C35"], "精度限 ppm", fill_pale2, font_label, center)
    paint(ws["D35"],
          '=IF(OR($B$3="",B35=""),"",'
          'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="L50",0.3,'
          'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="L1000",IF(B35<=100,0.3,IF(B35<=500,2,1.5)),'
          'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="M126",IF(B35<=100,0.4,IF(B35<=500,1.5,5)),'
          'IF(B35<=100,1,IF(B35<=500,1.5,3))))))',
          fill_gray, font_text, center, fmt="0.0")
    merge(ws, "E35:J35", "重复性 % = 样本标准差 / 平均值 × 100；判定看标准差是否 ≤ 精度限", fill_orange, font_small, left)

    for i, name in enumerate(["第1次", "第2次", "第3次", "第4次", "第5次", "第6次"], 1):
        paint(ws.cell(36, i), name, fill_pale2, font_label, center)
    paint(ws["G36"], "平均值", fill_pale2, font_label, center)
    paint(ws["H36"], "标准差", fill_pale2, font_label, center)
    paint(ws["I36"], "重复性 %", fill_pale2, font_label, center)
    paint(ws["J36"], "判定", fill_pale2, font_label, center)
    for c in range(1, 7):
        paint(ws.cell(37, c), None, fill_yellow, font_in, center, fmt="0.00")
    paint(ws["G37"], '=IF(COUNT(A37:F37)=0,"",AVERAGE(A37:F37))', fill_gray, font_text, center, fmt="0.00")
    paint(ws["H37"], '=IF(COUNT(A37:F37)<2,"",STDEV(A37:F37))', fill_gray, font_text, center, fmt="0.000")
    paint(ws["I37"], '=IF(OR(G37="",G37=0,H37=""),"",H37/G37*100)', fill_gray, font_text, center, fmt="0.000")
    paint(ws["J37"], '=IF(OR(H37="",D35=""),"",IF(H37<=D35,"合格","不合格"))', fill_gray, font_text, center)

    # 6 stability
    merge(ws, "A38:J38", "6  稳定性（零气、满度各 3 次）", fill_teal, font_sec, left)
    heads = ["通气", "标气 ppm", "第1次", "第2次", "第3次", "最小值", "最大值", "绝对误差", "漂移 %FS", "判定"]
    for i, h in enumerate(heads, 1):
        paint(ws.cell(39, i), h, fill_pale2, font_label, center)
    ws.row_dimensions[39].height = 26
    paint(ws["A40"], "零气", fill_pale, font_label, center)
    paint(ws["B40"], 0, fill_gray, font_text, center, fmt="0.0")
    paint(ws["A41"], "满度", fill_pale, font_label, center)
    paint(ws["B41"],
          '=IF($B$3="","",INDEX(判定标准!$J$3:$J$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))',
          fill_gray, font_text, center, fmt="0.0")
    for rr in (40, 41):
        for c in range(3, 6):
            paint(ws.cell(rr, c), None, fill_yellow, font_in, center, fmt="0.00")
        paint(ws.cell(rr, 6), '=IF(COUNT(C{0}:E{0})=0,"",MIN(C{0}:E{0}))'.format(rr),
              fill_gray, font_text, center, fmt="0.00")
        paint(ws.cell(rr, 7), '=IF(COUNT(C{0}:E{0})=0,"",MAX(C{0}:E{0}))'.format(rr),
              fill_gray, font_text, center, fmt="0.00")
        paint(ws.cell(rr, 8), '=IF(OR(F{0}="",G{0}="",B{0}=""),"",MAX(ABS(F{0}-B{0}),ABS(G{0}-B{0})))'.format(rr),
              fill_gray, font_text, center, fmt="0.00")
        paint(ws.cell(rr, 9), '=IF(OR(F{0}="",G{0}="",$B$4="",$B$4=0),"",(G{0}-F{0})/$B$4*100)'.format(rr),
              fill_gray, font_text, center, fmt="0.00")
        # judge abs error vs accuracy at that gas
        paint(ws.cell(rr, 10),
              '=IF(OR(H{0}="",$B$3=""),"",IF(H{0}<=IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="L50",1,'
              'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="L1000",1,'
              'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="M126",IF(B{0}<=100,1,10),'
              'IF(B{0}<=100,1.5,10)))),"合格","不合格"))'.format(rr),
              fill_gray, font_text, center)

    # 7 T90
    merge(ws, "A42:J42", "7  响应时间 T90", fill_teal, font_sec, left)
    paint(ws["A43"], "标气 ppm", fill_pale2, font_label, center)
    paint(ws["B43"],
          '=IF($B$3="","",INDEX(判定标准!$I$3:$I$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))',
          fill_gray, font_text, center, fmt="0.0")
    paint(ws["C43"], "T90 限 s", fill_pale2, font_label, center)
    paint(ws["D43"],
          '=IF($B$3="","",INDEX(判定标准!$F$3:$F$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))',
          fill_gray, font_text, center, fmt="0.0")
    paint(ws["E43"], "第1次", fill_pale2, font_label, center)
    paint(ws["F43"], "第2次", fill_pale2, font_label, center)
    paint(ws["G43"], "第3次", fill_pale2, font_label, center)
    paint(ws["H43"], "平均 s", fill_pale2, font_label, center)
    merge(ws, "I43:J43", "判定", fill_pale2, font_label, center)
    for col in ("E", "F", "G"):
        paint(ws["%s44" % col], None, fill_yellow, font_in, center, fmt="0.00")
    paint(ws["A44"], "T90 s", fill_pale, font_label, center)
    merge(ws, "B44:D44", "零气切换到响应气", fill_white, font_small, center)
    paint(ws["H44"], '=IF(COUNT(E44:G44)=0,"",AVERAGE(E44:G44))', fill_gray, font_text, center, fmt="0.00")
    paint(ws["I44"], '=IF(OR(H44="",D43=""),"",IF(H44<=D43,"合格","不合格"))', fill_gray, font_text, center)
    merge(ws, "I44:J44", None, fill_gray, font_text, center)
    ws["I44"].value = '=IF(OR(H44="",D43=""),"",IF(H44<=D43,"合格","不合格"))'

    # 8 specs
    merge(ws, "A45:J45", "8  技术指标（随型号带出）", fill_teal, font_sec, left)
    specs = [
        (46, "量程 ppm", "=$B$4"),
        (46, "T90 限 s", "=$D$43"),
    ]
    paint(ws["A46"], "量程 ppm", fill_pale2, font_label, center)
    paint(ws["B46"], "=$B$4", fill_gray, font_text, center, fmt="0")
    paint(ws["C46"], "准确度", fill_pale2, font_label, center)
    paint(ws["D46"],
          '=IF($B$3="","",IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="S46","低段 ≤1.5 / 高段 ≤±10 ppm",'
          'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="M126","低段 ≤±1 / 高段 ≤±10 ppm","≤ ±1 ppm")))',
          fill_gray, font_text, center)
    merge(ws, "D46:F46", None, fill_gray, font_text, center)
    ws["D46"].value = (
        '=IF($B$3="","",IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="S46","低段 ≤1.5 / 高段 ≤±10 ppm",'
        'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="M126","低段 ≤±1 / 高段 ≤±10 ppm","≤ ±1 ppm")))'
    )
    paint(ws["G46"], "T90 限 s", fill_pale2, font_label, center)
    paint(ws["H46"], "=$D$43", fill_gray, font_text, center, fmt="0.0")
    paint(ws["I46"], "温漂 /10℃", fill_pale2, font_label, center)
    paint(ws["J46"],
          '=IF($B$3="","",INDEX(判定标准!$G$3:$G$6,MATCH($B$3,判定标准!$B$3:$B$6,0)))',
          fill_gray, font_text, center, fmt="0.0")

    paint(ws["A47"], "精度", fill_pale2, font_label, center)
    merge(ws, "B47:F47",
          '=IF($B$3="","",IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="L50","0～50 ppm ≤ ±0.3 ppm",'
          'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="S46","0～100 ≤±1；100～500 ≤±1.5；500～1000 ≤±3",'
          'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="M126","0～100 ≤±0.4；100～500 ≤±1.5；500～1000 ≤±5",'
          '"0～100 ≤±0.3；100～500 ≤±2；500～1000 ≤±1.5"))))',
          fill_gray, font_text, left)
    ws["B47"].value = (
        '=IF($B$3="","",IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="L50","0～50 ppm ≤ ±0.3 ppm",'
        'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="S46","0～100 ≤±1；100～500 ≤±1.5；500～1000 ≤±3",'
        'IF(INDEX(判定标准!$A$3:$A$6,MATCH($B$3,判定标准!$B$3:$B$6,0))="M126","0～100 ≤±0.4；100～500 ≤±1.5；500～1000 ≤±5",'
        '"0～100 ≤±0.3；100～500 ≤±2；500～1000 ≤±1.5"))))'
    )
    paint(ws["G47"], "温漂页", fill_pale2, font_label, center)
    paint(ws["H47"], '=IF(B6="否","未做",温漂!E19)', fill_gray, font_text, center)
    merge(ws, "H47:J47", None, fill_gray, font_text, center)
    ws["H47"].value = '=IF(B6="否","未做",温漂!E19)'

    # 9 conclusion
    merge(ws, "A48:J48", "9  结论", fill_teal, font_sec, left)
    paint(ws["A49"], "自动结论", fill_pale2, font_label, center)
    formula_auto = (
        '=IF(B3="","",'
        'IF(OR(H12="不合格",H17="不合格",J33="不合格",J37="不合格",J40="不合格",J41="不合格",I44="不合格",'
        'AND(B6="是",温漂!E19="不合格")),"不合格",'
        'IF(AND(H12="合格",H17="合格",J33="合格",J37="合格",J40="合格",J41="合格",I44="合格",'
        'OR(B6="否",温漂!E19="合格")),"合格","")))'
    )
    merge(ws, "B49:C49", formula_auto, fill_gray, font_label, center)
    ws["B49"].value = formula_auto
    paint(ws["D49"], "最终结论", fill_pale2, font_label, center)
    merge(ws, "E49:F49", None, fill_yellow, font_in, center)
    paint(ws["E49"], '=B49', fill_yellow, font_in, center)
    ws["E49"].value = "=B49"
    merge(ws, "G49:J49", "最终结论可人工改。自动结论汇总外观、校准、示值、重复性、稳定性、T90；本次温漂为「是」时同时看温漂页。",
          fill_orange, font_small, left)

    paint(ws["A50"], "检验员", fill_pale2, font_label, center)
    merge(ws, "B50:C50", "=F6", fill_gray, font_text, center)
    ws["B50"].value = "=F6"
    paint(ws["D50"], "日期", fill_pale2, font_label, center)
    merge(ws, "E50:F50", "=H6", fill_gray, font_text, center)
    ws["E50"].value = "=H6"
    ws["E50"].number_format = "YYYY-MM-DD"
    paint(ws["G50"], "核对人", fill_pale2, font_label, center)
    merge(ws, "H50:J50", None, fill_yellow, font_in, center)

    merge(ws, "A51:J51",
          "黄色填写，灰色自动计算。示值误差标气随型号切换。原始过程可同时记在「原始记录」页。",
          fill_pale, font_small, left)

    # validations
    dv_model = DataValidation(type="list", formula1='"短/双量程 46mm,中/双量程 126mm,长/单量程 50ppm,长/双量程 182mm"',
                              allow_blank=True)
    dv_model.error = "请选择型号"
    dv_model.errorTitle = "型号"
    dv_model.add("B3")
    ws.add_data_validation(dv_model)

    dv_yn = DataValidation(type="list", formula1='"合格,不合格"', allow_blank=True)
    dv_yn.add("H9:H11")
    dv_yn.add("J15:J16")
    dv_yn.add("E49")
    ws.add_data_validation(dv_yn)

    dv_drift = DataValidation(type="list", formula1='"是,否"', allow_blank=False)
    dv_drift.add("B6")
    ws.add_data_validation(dv_drift)

    add_pass_fail(ws, "H12")
    add_pass_fail(ws, "H17")
    add_pass_fail(ws, "J25:J33")
    add_pass_fail(ws, "J37")
    add_pass_fail(ws, "J40:J41")
    add_pass_fail(ws, "I44")
    add_pass_fail(ws, "H47")
    add_pass_fail(ws, "B49")
    add_pass_fail(ws, "E49")

    ws.freeze_panes = "A8"
    ws.print_area = "A1:J51"
    ws.page_setup.fitToHeight = 2
    ws.row_dimensions[19].height = 18
    ws.row_dimensions[51].height = 18
    return ws


def patch_drift_refs(wb):
    ws = wb["温漂"]
    ws["B2"].value = "=出厂检验报告!B6"
    ws["D2"].value = "=出厂检验报告!B3"
    ws["G2"].value = "=出厂检验报告!B4"
    ws["L2"].value = "=出厂检验报告!F5"
    ws["J2"].value = '=IF(出厂检验报告!B3="","",INDEX(判定标准!$G$3:$G$6,MATCH(出厂检验报告!B3,判定标准!$B$3:$B$6,0)))'


def main():
    wb = Workbook()
    build_std(wb)
    build_raw(wb)
    build_drift(wb)
    build_report(wb)
    patch_drift_refs(wb)
    # freeze / print
    wb["出厂检验报告"].sheet_view.zoomScale = 110
    # define names
    wb.defined_names.add(DefinedName(name="型号", attr_text="出厂检验报告!$B$3"))
    wb.defined_names.add(DefinedName(name="量程", attr_text="出厂检验报告!$B$4"))
    # order
    # already created report at index 0
    wb.save(OUT)
    print("WROTE", OUT)


if __name__ == "__main__":
    main()
