# -*- coding: utf-8 -*-
"""
Generator for PoseKart University Project Report (BAO_CAO_DO_AN_POSEKART.docx).
Styled after the HCMUT (BK TP.HCM) academic report template with clean typography,
table borders, dynamic page numbering, verified codebase technical details,
editable team/course placeholders, and styled screenshot placeholder boxes.
"""

import os
import docx
from docx.shared import Inches, Pt, RGBColor, Cm
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn


FONT_BODY = "Times New Roman"
FONT_MONO = "Consolas"

COLOR_BK_BLUE = RGBColor(0, 82, 165)
COLOR_DARK_BLUE = RGBColor(15, 51, 102)
COLOR_TEXT_DARK = RGBColor(30, 41, 59)
COLOR_MUTED = RGBColor(100, 116, 139)
COLOR_PLACEHOLDER = RGBColor(180, 83, 9)


def set_run_font(run, font_name=FONT_BODY, size_pt=12, bold=False, italic=False, color=COLOR_TEXT_DARK):
    run.font.name = font_name
    rPr = run._element.get_or_add_rPr()
    rFonts = rPr.find(qn("w:rFonts"))
    if rFonts is None:
        rFonts = OxmlElement("w:rFonts")
        rPr.insert(0, rFonts)
    rFonts.set(qn("w:ascii"), font_name)
    rFonts.set(qn("w:hAnsi"), font_name)
    rFonts.set(qn("w:cs"), font_name)
    rFonts.set(qn("w:eastAsia"), font_name)
    run.font.size = Pt(size_pt)
    run.bold = bold
    run.italic = italic
    if color is not None:
        run.font.color.rgb = color


def set_cell_background(cell, fill_hex):
    tcPr = cell._tc.get_or_add_tcPr()
    existing = tcPr.find(qn("w:shd"))
    if existing is not None:
        tcPr.remove(existing)
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tcPr.append(shd)


def set_cell_margins(cell, top=100, bottom=100, left=140, right=140):
    tcPr = cell._tc.get_or_add_tcPr()
    existing = tcPr.find(qn("w:tcMar"))
    if existing is not None:
        tcPr.remove(existing)
    tcMar = OxmlElement("w:tcMar")
    for side, val in [("top", top), ("bottom", bottom), ("left", left), ("right", right)]:
        node = OxmlElement(f"w:{side}")
        node.set(qn("w:w"), str(val))
        node.set(qn("w:type"), "dxa")
        tcMar.append(node)
    tcPr.append(tcMar)


def set_table_borders(table, color="CBD5E1", sz="4", val="single"):
    tblPr = table._tbl.tblPr
    existing = tblPr.find(qn("w:tblBorders"))
    if existing is not None:
        tblPr.remove(existing)
    borders = parse_xml(
        f'<w:tblBorders {nsdecls("w")}>'
        f'<w:top w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:bottom w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:left w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:right w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:insideH w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:insideV w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'</w:tblBorders>'
    )
    tblPr.append(borders)


def set_cell_borders(cell, color="94A3B8", sz="8", val="dashed"):
    tcPr = cell._tc.get_or_add_tcPr()
    existing = tcPr.find(qn("w:tcBorders"))
    if existing is not None:
        tcPr.remove(existing)
    borders = parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:bottom w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:left w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:right w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'</w:tcBorders>'
    )
    tcPr.append(borders)


def add_paragraph_bottom_border(paragraph, color="0052A5", sz="8"):
    pPr = paragraph._p.get_or_add_pPr()
    pBdr = parse_xml(
        f'<w:pBdr {nsdecls("w")}>'
        f'<w:bottom w:val="single" w:sz="{sz}" w:space="4" w:color="{color}"/>'
        f'</w:pBdr>'
    )
    pPr.append(pBdr)


def add_paragraph_top_border(paragraph, color="CBD5E1", sz="6"):
    pPr = paragraph._p.get_or_add_pPr()
    pBdr = parse_xml(
        f'<w:pBdr {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="{sz}" w:space="4" w:color="{color}"/>'
        f'</w:pBdr>'
    )
    pPr.append(pBdr)


def add_word_field(paragraph, field_name, font_size=9.5, color=COLOR_MUTED):
    run_begin = paragraph.add_run()
    set_run_font(run_begin, FONT_BODY, font_size, color=color)
    fld_begin = OxmlElement("w:fldChar")
    fld_begin.set(qn("w:fldCharType"), "begin")
    run_begin._r.append(fld_begin)

    run_instr = paragraph.add_run()
    set_run_font(run_instr, FONT_BODY, font_size, color=color)
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = f" {field_name} "
    run_instr._r.append(instr)

    run_sep = paragraph.add_run()
    set_run_font(run_sep, FONT_BODY, font_size, color=color)
    fld_sep = OxmlElement("w:fldChar")
    fld_sep.set(qn("w:fldCharType"), "separate")
    run_sep._r.append(fld_sep)

    run_val = paragraph.add_run("1")
    set_run_font(run_val, FONT_BODY, font_size, color=color)

    run_end = paragraph.add_run()
    set_run_font(run_end, FONT_BODY, font_size, color=color)
    fld_end = OxmlElement("w:fldChar")
    fld_end.set(qn("w:fldCharType"), "end")
    run_end._r.append(fld_end)


def add_p(doc, text, bold=False, italic=False, size=12, color=COLOR_TEXT_DARK,
          align=WD_ALIGN_PARAGRAPH.JUSTIFY, space_after=6, space_before=0,
          line_spacing=1.25, first_line_indent_cm=0.0):
    p = doc.add_paragraph()
    p.alignment = align
    p.paragraph_format.space_before = Pt(space_before)
    p.paragraph_format.space_after = Pt(space_after)
    p.paragraph_format.line_spacing = line_spacing
    if first_line_indent_cm > 0:
        p.paragraph_format.first_line_indent = Cm(first_line_indent_cm)
    r = p.add_run(text)
    set_run_font(r, FONT_BODY, size, bold=bold, italic=italic, color=color)
    return p


def add_rich_bullet(doc, lead_bold, body_text, size=12):
    p = doc.add_paragraph(style="List Bullet")
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.line_spacing = 1.2
    if lead_bold:
        r1 = p.add_run(lead_bold)
        set_run_font(r1, FONT_BODY, size, bold=True, color=COLOR_DARK_BLUE)
    r2 = p.add_run(body_text)
    set_run_font(r2, FONT_BODY, size, bold=False, color=COLOR_TEXT_DARK)
    return p


def add_h1(doc, text, page_break=True):
    if page_break:
        doc.add_page_break()
    p = doc.add_paragraph(style="Heading 1")
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(10)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text.upper())
    set_run_font(r, FONT_BODY, 15.5, bold=True, color=COLOR_BK_BLUE)
    add_paragraph_bottom_border(p, color="0052A5", sz="10")
    return p


def add_h2(doc, text):
    p = doc.add_paragraph(style="Heading 2")
    p.paragraph_format.space_before = Pt(12)
    p.paragraph_format.space_after = Pt(6)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    set_run_font(r, FONT_BODY, 13.5, bold=True, color=COLOR_DARK_BLUE)
    return p


def add_h3(doc, text):
    p = doc.add_paragraph(style="Heading 3")
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    set_run_font(r, FONT_BODY, 12, bold=True, italic=False, color=COLOR_TEXT_DARK)
    return p


def add_callout(doc, title, text, fill_hex="EFF6FF", border_hex="2563EB"):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    cell.width = Inches(6.4)
    set_cell_background(cell, fill_hex)
    set_cell_margins(cell, top=110, bottom=110, left=160, right=150)
    tcPr = cell._tc.get_or_add_tcPr()
    borders = parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="none"/><w:right w:val="none"/><w:bottom w:val="none"/>'
        f'<w:left w:val="single" w:sz="24" w:space="0" w:color="{border_hex}"/>'
        f'</w:tcBorders>'
    )
    tcPr.append(borders)
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.line_spacing = 1.2
    rt = p.add_run(title + ": ")
    set_run_font(rt, FONT_BODY, 11.5, bold=True, color=COLOR_DARK_BLUE)
    rb = p.add_run(text)
    set_run_font(rb, FONT_BODY, 11.5, bold=False, color=COLOR_TEXT_DARK)
    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)


def add_code_block(doc, title, code_text):
    cap = doc.add_paragraph()
    cap.paragraph_format.space_before = Pt(6)
    cap.paragraph_format.space_after = Pt(2)
    cap.paragraph_format.keep_with_next = True
    rc = cap.add_run(title)
    set_run_font(rc, FONT_BODY, 10.5, bold=True, italic=True, color=COLOR_MUTED)

    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    cell.width = Inches(6.4)
    set_cell_background(cell, "F8FAFC")
    set_cell_margins(cell, top=100, bottom=100, left=140, right=140)
    set_cell_borders(cell, color="CBD5E1", sz="6", val="single")
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.1
    r = p.add_run(code_text.strip())
    set_run_font(r, FONT_MONO, 9.0, color=COLOR_TEXT_DARK)

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)


def add_figure_placeholder(doc, fig_num, caption, capture_hint):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    cell.width = Inches(6.3)
    cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
    set_cell_background(cell, "FFFBEB")
    set_cell_margins(cell, top=260, bottom=260, left=180, right=180)
    set_cell_borders(cell, color="D97706", sz="8", val="dashed")

    p1 = cell.paragraphs[0]
    p1.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p1.paragraph_format.space_before = Pt(4)
    p1.paragraph_format.space_after = Pt(4)
    r1 = p1.add_run(f"[CHÈN HÌNH ẢNH MINH HỌA — HÌNH {fig_num}]")
    set_run_font(r1, FONT_BODY, 11.5, bold=True, color=COLOR_PLACEHOLDER)

    p2 = cell.add_paragraph()
    p2.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p2.paragraph_format.space_before = Pt(0)
    p2.paragraph_format.space_after = Pt(4)
    r2 = p2.add_run(f"Gợi ý ảnh cần chụp: {capture_hint}")
    set_run_font(r2, FONT_BODY, 10.5, italic=True, color=COLOR_MUTED)

    cap = doc.add_paragraph()
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.space_before = Pt(4)
    cap.paragraph_format.space_after = Pt(8)
    rc = cap.add_run(f"Hình {fig_num}: {caption}")
    set_run_font(rc, FONT_BODY, 11, italic=True, bold=True, color=COLOR_DARK_BLUE)


def add_styled_table(doc, headers, rows, col_widths_inches=None, align_cols=None):
    tbl = doc.add_table(rows=1 + len(rows), cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(tbl, color="94A3B8", sz="4", val="single")

    hdr_cells = tbl.rows[0].cells
    for idx, h_text in enumerate(headers):
        cell = hdr_cells[idx]
        if col_widths_inches:
            cell.width = Inches(col_widths_inches[idx])
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        set_cell_background(cell, "0052A5")
        set_cell_margins(cell, top=90, bottom=90, left=100, right=100)
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_before = Pt(0)
        p.paragraph_format.space_after = Pt(0)
        r = p.add_run(h_text)
        set_run_font(r, FONT_BODY, 11, bold=True, color=RGBColor(255, 255, 255))

    for r_idx, row_data in enumerate(rows):
        row_cells = tbl.rows[r_idx + 1].cells
        bg_hex = "F8FAFC" if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, val in enumerate(row_data):
            cell = row_cells[c_idx]
            if col_widths_inches:
                cell.width = Inches(col_widths_inches[c_idx])
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            set_cell_background(cell, bg_hex)
            set_cell_margins(cell, top=80, bottom=80, left=100, right=100)
            p = cell.paragraphs[0]
            p.alignment = align_cols[c_idx] if align_cols else WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_before = Pt(0)
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.15
            r = p.add_run(str(val))
            is_bold = (c_idx == 0)
            set_run_font(r, FONT_BODY, 10.5, bold=is_bold, color=COLOR_TEXT_DARK)

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(6)
    return tbl


def build_cover_page(doc):
    p_top = add_p(
        doc,
        "ĐẠI HỌC QUỐC GIA THÀNH PHỐ HỒ CHÍ MINH\nTRƯỜNG ĐẠI HỌC BÁCH KHOA\nKHOA KHOA HỌC VÀ KỸ THUẬT MÁY TÍNH",
        bold=True,
        size=13,
        color=COLOR_DARK_BLUE,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_after=14,
        line_spacing=1.3,
    )
    add_paragraph_bottom_border(p_top, color="0052A5", sz="8")

    if os.path.exists("bk_logo.png"):
        p_logo = doc.add_paragraph()
        p_logo.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p_logo.paragraph_format.space_before = Pt(18)
        p_logo.paragraph_format.space_after = Pt(18)
        p_logo.add_run().add_picture("bk_logo.png", width=Inches(1.6))
    else:
        tbl_logo = doc.add_table(rows=1, cols=1)
        tbl_logo.alignment = WD_TABLE_ALIGNMENT.CENTER
        c_logo = tbl_logo.cell(0, 0)
        c_logo.width = Inches(2.2)
        set_cell_background(c_logo, "F8FAFC")
        set_cell_margins(c_logo, top=220, bottom=220, left=100, right=100)
        set_cell_borders(c_logo, color="94A3B8", sz="6", val="dashed")
        pl = c_logo.paragraphs[0]
        pl.alignment = WD_ALIGN_PARAGRAPH.CENTER
        rl = pl.add_run("[CHÈN LOGO TRƯỜNG\nĐH BÁCH KHOA TP.HCM]")
        set_run_font(rl, FONT_BODY, 10.5, bold=True, color=COLOR_MUTED)

    add_p(
        doc,
        "BÁO CÁO BÀI TẬP LỚN / ĐỒ ÁN MÔN HỌC",
        bold=True,
        size=18,
        color=COLOR_BK_BLUE,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_before=24,
        space_after=6,
    )
    add_p(
        doc,
        "[TÊN MÔN HỌC — MÃ MÔN HỌC]",
        bold=True,
        size=13,
        color=COLOR_TEXT_DARK,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_after=20,
    )

    tbl_title = doc.add_table(rows=1, cols=1)
    tbl_title.alignment = WD_TABLE_ALIGNMENT.CENTER
    ct = tbl_title.cell(0, 0)
    ct.width = Inches(6.2)
    set_cell_background(ct, "F1F5F9")
    set_cell_margins(ct, top=180, bottom=180, left=180, right=180)
    set_cell_borders(ct, color="0052A5", sz="12", val="single")

    pt1 = ct.paragraphs[0]
    pt1.alignment = WD_ALIGN_PARAGRAPH.CENTER
    pt1.paragraph_format.space_before = Pt(0)
    pt1.paragraph_format.space_after = Pt(6)
    rt1 = pt1.add_run("ĐỀ TÀI: POSEKART")
    set_run_font(rt1, FONT_BODY, 17, bold=True, color=COLOR_BK_BLUE)

    pt2 = ct.add_paragraph()
    pt2.alignment = WD_ALIGN_PARAGRAPH.CENTER
    pt2.paragraph_format.space_before = Pt(0)
    pt2.paragraph_format.space_after = Pt(0)
    pt2.paragraph_format.line_spacing = 1.25
    rt2 = pt2.add_run(
        "Xây dựng trò chơi đua xe Arcade 3D tương tác theo thời gian thực\n"
        "bằng Thị giác máy tính (MediaPipe) và hỗ trợ Chơi mạng trực tuyến"
    )
    set_run_font(rt2, FONT_BODY, 12.5, bold=True, color=COLOR_DARK_BLUE)

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(24)
    sp.paragraph_format.space_after = Pt(8)

    info_rows = [
        ("Giảng viên hướng dẫn:", "[Họ và tên Giảng viên hướng dẫn]"),
        ("Lớp / Nhóm thực hiện:", "[Mã lớp — Nhóm thực hiện]"),
        ("Thành viên thực hiện:", "[1. Họ và tên SV 1 — MSSV: ........]"),
        ("", "[2. Họ và tên SV 2 — MSSV: ........]"),
        ("", "[3. Họ và tên SV 3 — MSSV: ........]"),
        ("Công nghệ chính:", "Unity Engine (C#), MediaPipe HandLandmarker (Python), OpenCV, UDP Sockets, UGS Multiplayer & Netcode"),
    ]
    tbl_info = doc.add_table(rows=len(info_rows), cols=2)
    tbl_info.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, (k, v) in enumerate(info_rows):
        c0, c1 = tbl_info.rows[i].cells
        c0.width = Inches(2.2)
        c1.width = Inches(4.0)
        set_cell_margins(c0, top=60, bottom=60, left=80, right=80)
        set_cell_margins(c1, top=60, bottom=60, left=80, right=80)
        p0 = c0.paragraphs[0]
        p0.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p0.paragraph_format.space_after = Pt(0)
        r0 = p0.add_run(k)
        set_run_font(r0, FONT_BODY, 11.5, bold=True, color=COLOR_DARK_BLUE)

        p1 = c1.paragraphs[0]
        p1.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p1.paragraph_format.space_after = Pt(0)
        r1 = p1.add_run(v)
        set_run_font(r1, FONT_BODY, 11.5, bold=False, color=COLOR_TEXT_DARK)

    add_p(
        doc,
        "TP. HỒ CHÍ MINH — THÁNG 12/2026",
        bold=True,
        size=12,
        color=COLOR_DARK_BLUE,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_before=36,
        space_after=0,
    )


def setup_headers_footers(section):
    header = section.header
    hp = header.paragraphs[0]
    hp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    hp.paragraph_format.space_after = Pt(4)
    hr = hp.add_run("Trường ĐH Bách Khoa TP.HCM — Báo cáo Đồ án / Bài tập lớn: PoseKart")
    set_run_font(hr, FONT_BODY, 9.5, italic=True, color=COLOR_MUTED)
    add_paragraph_bottom_border(hp, color="0052A5", sz="6")

    footer = section.footer
    fp = footer.paragraphs[0]
    fp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    fp.paragraph_format.space_before = Pt(4)
    add_paragraph_top_border(fp, color="CBD5E1", sz="6")
    fr1 = fp.add_run("Khoa Khoa học và Kỹ thuật Máy tính   |   Trang ")
    set_run_font(fr1, FONT_BODY, 9.5, color=COLOR_MUTED)
    add_word_field(fp, "PAGE", font_size=9.5, color=COLOR_MUTED)
    fr2 = fp.add_run(" / ")
    set_run_font(fr2, FONT_BODY, 9.5, color=COLOR_MUTED)
    add_word_field(fp, "NUMPAGES", font_size=9.5, color=COLOR_MUTED)


def build_front_matter(doc):
    add_h1(doc, "Mục lục", page_break=True)
    add_callout(
        doc,
        "Lưu ý trình bày",
        "Sau khi chèn đầy đủ hình ảnh chụp màn hình và điền thông tin giảng viên/thành viên, người làm báo cáo có thể cập nhật số trang trong bảng Mục lục bên dưới hoặc sử dụng tính năng References -> Update Table của Microsoft Word (các đề mục chương đều đã gán style Heading 1/2/3 chuẩn).",
        fill_hex="FFFBEB",
        border_hex="D97706",
    )

    toc_entries = [
        ("CHƯƠNG 1. TỔNG QUAN VÀ ĐỘNG CƠ NGHIÊN CỨU", True),
        ("    1.1. Bối cảnh và Bài toán đặt ra", False),
        ("    1.2. Động cơ xây dựng dự án PoseKart", False),
        ("    1.3. Phạm vi đề tài và Đối tượng sử dụng", False),
        ("CHƯƠNG 2. MỤC TIÊU VÀ YÊU CẦU HỆ THỐNG", True),
        ("    2.1. Mục tiêu chức năng", False),
        ("    2.2. Yêu cầu phi chức năng và Trải nghiệm người dùng", False),
        ("CHƯƠNG 3. KIẾN TRÚC TỔNG THỂ VÀ LUỒNG DỮ LIỆU", True),
        ("    3.1. Mô hình kiến trúc lai Hybrid Process (Unity C# + Python)", False),
        ("    3.2. Giao thức truyền thông đa kênh UDP (5052, 5053, 5054)", False),
        ("    3.3. Cấu trúc các màn chơi (Scenes) trong bản dựng", False),
        ("CHƯƠNG 4. CƠ SỞ LÝ THUYẾT VÀ GIẢI THUẬT CỐT LÕI", True),
        ("    4.1. Nhận diện khớp bàn tay MediaPipe HandLandmarker và Tâm lòng bàn tay", False),
        ("    4.2. Giải thuật vô lăng ảo, Dead-zone, Độ nhạy phi tuyến và Bộ lọc làm mượt", False),
        ("    4.3. Nhận diện cử chỉ ổn định theo thời gian (Debounce & Cooldown)", False),
        ("    4.4. Hỗ trợ bám đường thông minh (Smart Steering trên RacingLine)", False),
        ("    4.5. Động lực học xe Arcade, Tự động Drift (Auto-Drift) và Tầng tăng tốc Nitro", False),
        ("    4.6. Trí tuệ nhân tạo đối thủ (AIRacerBrain) và Vũ khí HomingKartMissile", False),
        ("    4.7. Đồng bộ trực tuyến với Unity Gaming Services và Netcode", False),
        ("CHƯƠNG 5. THIẾT KẾ GIAO DIỆN VÀ TRẢI NGHIỆM NGƯỜI DÙNG", True),
        ("    5.1. Luồng màn hình tổng thể và Chọn phương tiện", False),
        ("    5.2. Khung hình Webcam nhúng góc màn hình và HUD thi đấu", False),
        ("    5.3. Sảnh chờ trực tuyến (Online Lobby) và Bảng phím tắt thao tác", False),
        ("CHƯƠNG 6. CHI TIẾT CÀI ĐẶT VÀ KIỂM THỬ VẬN HÀNH", True),
        ("    6.1. Chi tiết cài đặt phân hệ Thị giác máy tính (Python)", False),
        ("    6.2. Chi tiết cài đặt phân hệ Vật lý, Hỗ trợ lái và Multiplayer (C#)", False),
        ("    6.3. Bảng tham số cấu hình thực tế và Kết quả kiểm thử chức năng", False),
        ("CHƯƠNG 7. HƯỚNG DẪN CÀI ĐẶT, ĐÓNG GÓI VÀ VẬN HÀNH", True),
        ("CHƯƠNG 8. ĐÁNH GIÁ VÀ HƯỚNG PHÁT TRIỂN", True),
        ("CHƯƠNG 9. PHÂN CÔNG CÔNG VIỆC VÀ NHẬT KÝ THỰC HIỆN", True),
        ("TÀI LIỆU THAM KHẢO", True),
    ]
    for label, is_main in toc_entries:
        p = doc.add_paragraph()
        p.paragraph_format.space_before = Pt(3 if is_main else 1)
        p.paragraph_format.space_after = Pt(2)
        p.paragraph_format.line_spacing = 1.15
        r = p.add_run(label)
        set_run_font(
            r,
            FONT_BODY,
            11.5 if is_main else 11,
            bold=is_main,
            color=COLOR_DARK_BLUE if is_main else COLOR_TEXT_DARK,
        )

    add_h2(doc, "Danh mục các từ viết tắt và thuật ngữ")
    abbr_rows = [
        ("AI", "Artificial Intelligence — Trí tuệ nhân tạo điều khiển xe đối thủ tự động."),
        ("CV", "Computer Vision — Thị giác máy tính xử lý khung hình webcam."),
        ("EMA", "Exponential Moving Average — Bộ lọc trung bình trượt hàm mũ làm mượt góc lái."),
        ("FPS", "Frames Per Second — Số khung hình mỗi giây."),
        ("HUD", "Heads-Up Display — Giao diện hiển thị thông số trực tiếp trong trận đấu."),
        ("NGO", "Unity Netcode for GameObjects — Thư viện đồng bộ trạng thái mạng trong Unity."),
        ("UDP", "User Datagram Protocol — Giao thức truyền gói tin độ trễ thấp không kết nối."),
        ("UGS", "Unity Gaming Services — Hệ dịch vụ đám mây (Core, Authentication, Multiplayer)."),
        ("URP", "Universal Render Pipeline — Đường ống kết xuất đồ họa tối ưu của Unity."),
    ]
    add_styled_table(doc, ["Thuật ngữ", "Diễn giải"], abbr_rows, col_widths_inches=[1.4, 5.0])


def build_chapter_1_2(doc):
    add_h1(doc, "Chương 1. Tổng quan và Động cơ nghiên cứu", page_break=True)

    add_h2(doc, "1.1. Bối cảnh và Bài toán đặt ra")
    add_p(
        doc,
        "Thể loại game đua xe Arcade (như dòng game Mario Kart) từ lâu đã trở thành chuẩn mực giải trí nhờ nhịp độ nhanh, cơ chế vào cua mượt mà (drift), sử dụng vật phẩm tương tác và khả năng chơi cùng nhiều người. Tuy nhiên, phần lớn các trò chơi đua xe trên máy tính cá nhân (PC) hiện nay vẫn phụ thuộc hoàn toàn vào bàn phím hoặc tay cầm truyền thống (gamepad/vô lăng chuyên dụng). Trong khi bàn phím chỉ cho tín hiệu rời rạc (bật/tắt), các thiết bị vô lăng vật lý lại có chi phí cao và cồng kềnh đối với đại đa số sinh viên, người dùng phổ thông.",
        first_line_indent_cm=0.6,
    )
    add_p(
        doc,
        "Sự phát triển của các thư viện học sâu gọn nhẹ trên CPU — tiêu biểu là MediaPipe của Google kết hợp cùng OpenCV — đã mở ra hướng tiếp cận tự nhiên hơn: tận dụng chính webcam tích hợp sẵn trên laptop để biến đôi bàn tay người chơi thành một bộ điều khiển vô lăng ảo theo thời gian thực.",
        first_line_indent_cm=0.6,
    )

    add_h2(doc, "1.2. Động cơ xây dựng dự án PoseKart")
    add_p(
        doc,
        "Dự án PoseKart được xây dựng nhằm giải quyết đồng thời hai bài toán kỹ thuật: (1) kết nối một tiến trình Thị giác máy tính bằng Python vào Unity Engine với độ trễ cực thấp mà không làm nghẽn luồng dựng hình 3D; và (2) tinh chỉnh cảm giác lái bằng webcam sao cho ổn định, dễ làm quen như bàn phím nhờ các cơ chế trợ lái (Smart Steering), tự động drift (Auto-Drift) và xem trước khung hình webcam nhúng trực tiếp trong giao diện game.",
        first_line_indent_cm=0.6,
    )

    add_h2(doc, "1.3. Phạm vi đề tài và Đối tượng sử dụng")
    add_rich_bullet(doc, "Phạm vi nền tảng: ", "Hệ điều hành Windows chạy Unity Engine cùng tiến trình nhận diện bàn tay Python/Executable đóng gói kèm trong thư mục dự án, hỗ trợ webcam tiêu chuẩn thông qua DirectShow (CAP_DSHOW).")
    add_rich_bullet(doc, "Phạm vi chức năng: ", "Điều khiển xe bằng cử chỉ tay (2 tay hoặc 1 tay Comfort Mode) hoặc bàn phím chuẩn, đường đua 3D kèm hệ thống điểm kiểm tra (checkpoint), AI đối thủ 11 trạng thái, vũ khí dẫn đường, và phòng chơi mạng trực tuyến qua Join Code.")
    add_rich_bullet(doc, "Đối tượng hướng tới: ", "Người chơi game giải trí trên laptop có webcam, đồng thời đóng vai trò một mô hình tham khảo kỹ thuật cho sinh viên nghiên cứu tích hợp Computer Vision vào ứng dụng đồ họa 3D thời gian thực.")

    add_h1(doc, "Chương 2. Mục tiêu và Yêu cầu hệ thống", page_break=True)

    add_h2(doc, "2.1. Mục tiêu chức năng")
    add_rich_bullet(doc, "Điều khiển lái bằng bàn tay thời gian thực: ", "Nhận diện 21 điểm mốc khớp tay bằng MediaPipe HandLandmarker, quy đổi thành góc lái vô lăng ảo mượt mà và cử chỉ kích hoạt Phanh, Vật phẩm, Tăng tốc (Nitro).")
    add_rich_bullet(doc, "Trải nghiệm lái hỗ trợ người mới (Smart Steering & Auto-Drift): ", "Tích hợp hỗ trợ giữ làn thông minh dựa trên đường đua tham chiếu (RacingLine) và cơ chế tự động vào cua trượt bánh (auto_drift) khi đạt ngưỡng tốc độ và góc đánh lái, loại bỏ yêu cầu giữ cử chỉ drift phức tạp.")
    add_rich_bullet(doc, "Động lực học xe Arcade và Hệ thống Nitro phân tầng: ", "Mô phỏng tăng tốc, độ trượt ngang, góc nghiêng thân xe đồng bộ với hiệu ứng hạt, tia lửa và bốn mức Nitro tích lũy (Single, Double, Perfect, Shockwave).")
    add_rich_bullet(doc, "Tương tác AI và Vũ khí: ", "Xây dựng xe AI biết quan sát khúc cua phía trước, né biên và cạnh tranh, cùng vật phẩm tên lửa truy đuổi mục tiêu HomingKartMissile đồng bộ mạng.")
    add_rich_bullet(doc, "Chơi mạng trực tuyến: ", "Tạo và tham gia phòng chơi tối đa 8 người thông qua Unity Gaming Services (UGS Multiplayer) và mã phòng (JoinCode).")

    add_h2(doc, "2.2. Yêu cầu phi chức năng và Trải nghiệm người dùng")
    add_styled_table(
        doc,
        ["Hạng mục", "Yêu cầu kỹ thuật đặt ra", "Giải pháp áp dụng trong PoseKart"],
        [
            ("Độ trễ điều khiển", "Phản hồi tay lái tức thời, không chặn khung hình Unity.", "Tách tiến trình Python chạy ẩn, truyền gói JSON qua UDP cổng 5052."),
            ("Hiển thị Webcam", "Người chơi thấy tay mình ngay trong game, không cần Alt-Tab.", "Nén JPEG 320x240 kèm header PKFG truyền qua UDP 5053 lên RawImage."),
            ("Độ ổn định cử chỉ", "Không kích hoạt nhầm Nitro/Item khi lắc tay lái.", "Áp dụng min_gesture_hold_sec = 0.16s và gesture_cooldown_sec = 0.35s."),
            ("Cân bằng tốc độ", "Chế độ Hand Tracking dễ kiểm soát ở tốc độ cao.", "Tham số handControlMaxSpeedMultiplier = 0.8f kết hợp Smart Steering."),
            ("Vòng đời tiến trình", "Tự động mở và đóng tiến trình CV theo vòng đời game.", "PoseKartHandTrackingProcessLauncher gửi lệnh QUIT qua UDP 5054 khi thoát."),
        ],
        col_widths_inches=[1.5, 2.2, 2.7],
    )


def build_chapter_3(doc):
    add_h1(doc, "Chương 3. Kiến trúc tổng thể và Luồng dữ liệu", page_break=True)

    add_h2(doc, "3.1. Mô hình kiến trúc lai Hybrid Process (Unity C# + Python)")
    add_p(
        doc,
        "Thay vì nhúng trực tiếp trình thông dịch Python vào trong Unity (vốn dễ gây xung đột bộ nhớ, khóa GIL và giảm tốc độ dựng hình 3D), PoseKart áp dụng mô hình đa tiến trình (Multi-process Architecture). Khi người chơi vào màn chơi, thành phần PoseKartHandTrackingProcessLauncher.cs tự động khởi chạy tiến trình thị giác máy tính dưới chế độ ẩn cửa sổ (CreateNoWindow = true, ProcessWindowStyle.Hidden) với tham số --no-window --stream-preview.",
        first_line_indent_cm=0.6,
    )
    add_p(
        doc,
        "Thứ tự ưu tiên tìm tệp thực thi được thiết kế linh hoạt cho cả môi trường phát triển (Editor) và bản đóng gói (Build): đầu tiên kiểm tra StreamingAssets/HandTracking/hand_control.exe; nếu chưa có bản build thực thi thì tìm HandTracking/hand_control.py trong Unity Editor hoặc StreamingAssets/HandTracking/hand_control.py.",
        first_line_indent_cm=0.6,
    )

    add_figure_placeholder(
        doc,
        "3.1",
        "Sơ đồ kiến trúc đa tiến trình và luồng dữ liệu 3 kênh UDP giữa Python và Unity.",
        "Sơ đồ khối (hoặc ảnh chụp Unity Editor kèm tiến trình Python đang stream webcam góc màn hình) minh họa kết nối cổng 5052, 5053, 5054.",
    )

    add_h2(doc, "3.2. Giao thức truyền thông đa kênh UDP (5052, 5053, 5054)")
    add_p(
        doc,
        "Việc giao tiếp giữa hai tiến trình trên máy cục bộ (localhost) được chia thành 3 kênh UDP chuyên biệt nhằm tách bạch dữ liệu điều khiển tần số cao với luồng hình ảnh và lệnh cấu hình:",
        first_line_indent_cm=0.6,
    )
    add_styled_table(
        doc,
        ["Cổng UDP", "Chiều truyền", "Thành phần gửi / nhận", "Định dạng & Mục đích sử dụng"],
        [
            ("5052", "Python -> Unity", "hand_control.py -> PoseKartHandInputProvider.cs", "Gói tin JSON chứa góc lái đã chuẩn hóa, trạng thái ga/phanh, cờ kích hoạt Item, Nitro."),
            ("5053", "Python -> Unity", "PreviewStreamer -> PoseKartHandCameraPreview.cs", "Luồng ảnh JPEG độ phân giải 320x240 bắt đầu bằng 4 byte định danh 'PKFG' hiển thị lên UI RawImage."),
            ("5054", "Unity -> Python", "PoseKartHandCameraPreview / Launcher -> CommandReceiver", "Các lệnh điều khiển từ xa một chiều: C (Calibrate), R (Reset), I (Invert), M (đổi chế độ 1 tay/2 tay), QUIT (tắt an toàn)."),
        ],
        col_widths_inches=[0.9, 1.2, 2.0, 2.3],
    )

    add_h2(doc, "3.3. Cấu trúc các màn chơi (Scenes) trong bản dựng")
    add_p(
        doc,
        "Theo cấu hình Build Settings (ProjectSettings/EditorBuildSettings.asset), trò chơi bao gồm 3 Scene chính được kích hoạt tuần tự theo trải nghiệm của người chơi:",
        first_line_indent_cm=0.6,
    )
    add_rich_bullet(doc, "PoseKart_VehicleSelect.unity: ", "Màn hình khởi đầu cho phép lựa chọn mẫu xe, chuyển đổi chế độ chơi đơn hoặc trực tuyến.")
    add_rich_bullet(doc, "PoseKart_OnlineLobby.unity: ", "Sảnh chờ trực tuyến kết nối Unity Gaming Services, tạo phòng lấy JoinCode hoặc nhập mã để vào phòng bạn bè.")
    add_rich_bullet(doc, "PoseKart_ReferenceIsland.unity: ", "Đường đua chính trên đảo 3D tích hợp hệ thống checkpoint, dải đường đua tham chiếu (RacingLine), hộp vật phẩm, đối thủ AI và HUD thi đấu.")


def build_chapter_4(doc):
    add_h1(doc, "Chương 4. Cơ sở lý thuyết và Giải thuật cốt lõi", page_break=True)

    add_h2(doc, "4.1. Nhận diện khớp bàn tay MediaPipe HandLandmarker và Tâm lòng bàn tay")
    add_p(
        doc,
        "Phân hệ HandTracking/hand_control.py sử dụng OpenCV (khởi tạo camera qua backend CAP_DSHOW trên Windows để giảm độ trễ mở luồng) kết hợp mô hình MediaPipe HandLandmarker. Với mỗi bàn tay phát hiện được trong khung hình, mô hình trả về 21 điểm mốc không gian (landmarks từ chỉ số 0 đến 20).",
        first_line_indent_cm=0.6,
    )
    add_p(
        doc,
        "Thay vì dùng đầu ngón tay vốn dễ rung lắc khi người chơi co duỗi ngón tay để kích hoạt vật phẩm hoặc phanh, mô-đun virtual_steering.py tính toán tâm lòng bàn tay thông qua hàm calculate_palm_center từ các điểm mốc ổn định vùng cổ tay và gốc các ngón (như wrist và gốc ngón trỏ/giữa/áp út/út). Ngoài ra, thuật toán Player Lock giúp khóa bám theo hai bàn tay chính gần vùng trung tâm khung hình nhất, tránh nhiễu khi có người khác đi ngang phía sau.",
        first_line_indent_cm=0.6,
    )

    add_h2(doc, "4.2. Giải thuật vô lăng ảo, Dead-zone, Độ nhạy phi tuyến và Bộ lọc làm mượt")
    add_p(
        doc,
        "Ở chế độ hai tay tiêu chuẩn, từ hai tâm lòng bàn tay trái P_L(x_1, y_1) và phải P_R(x_2, y_2), góc nghiêng của vô lăng ảo được xác định bằng hàm lượng giác:",
        first_line_indent_cm=0.6,
    )
    add_p(
        doc,
        "theta = atan2(y_2 - y_1, x_2 - x_1)",
        bold=True,
        italic=True,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_before=4,
        space_after=6,
    )
    add_p(
        doc,
        "Ở chế độ 1 tay (Comfort Mode), hệ thống chuyển sang đo độ lệch ngang của tâm bàn tay so với điểm chuẩn đã hiệu chỉnh. Sau khi trừ đi sai số góc chuẩn (calibration offset), tín hiệu góc trải qua 4 bước xử lý từ HandTracking/calibration.json:",
        first_line_indent_cm=0.6,
    )
    add_rich_bullet(doc, "Vùng chết (Dead-zone): ", "Với dead_zone_deg = 10.5 độ, mọi rung động nhỏ quanh vị trí cân bằng đều quy về góc lái 0 nhằm giúp xe chạy thẳng ổn định.")
    add_rich_bullet(doc, "Chuẩn hóa theo biên độ tối đa: ", "Góc vượt ngưỡng vùng chết được ánh xạ tuyến tính về đoạn [0, 1] tới giới hạn max_steering_angle_deg = 40.0 độ.")
    add_rich_bullet(doc, "Đường cong phi tuyến (Steering Curve): ", "Áp dụng hàm lũy thừa với steering_curve_exponent = 1.15 để giảm độ nhạy ở góc xoay nhỏ (vào cua nhẹ chính xác hơn) nhưng vẫn đủ gắt ở góc xoay lớn.")
    add_rich_bullet(doc, "Làm mượt EMA hai tầng: ", "Lọc góc đầu vào với steering_angle_smoothing = 0.55 và lọc giá trị đầu ra vô lăng với steering_smoothing = 0.50 để triệt tiêu nhiễu giật khung hình webcam.")

    add_h2(doc, "4.3. Nhận diện cử chỉ ổn định theo thời gian (Debounce & Cooldown)")
    add_p(
        doc,
        "Trong phiên bản hoàn thiện (HandTracking/gesture_detector.py), toàn bộ cử chỉ drift thủ công bằng tay đã được loại bỏ hoàn toàn (drift = False) để người chơi tập trung giữ ổn định vô lăng ảo, nhường phần vào cua trượt bánh cho hệ thống tự động drift. Các cử chỉ còn lại được lọc qua bộ đếm giữ trạng thái tối thiểu min_gesture_hold_sec = 0.16 giây và thời gian hồi gesture_cooldown_sec = 0.35 giây nhằm chống kích hoạt nhầm:",
        first_line_indent_cm=0.6,
    )
    add_styled_table(
        doc,
        ["Chế độ điều khiển", "Cử chỉ nhận diện", "Hành động trong PoseKart"],
        [
            ("Hai tay (Mặc định)", "Cả hai tay đều mở lòng bàn tay (OPEN_PALM)", "Phanh / Giảm tốc (Brake)"),
            ("Hai tay (Mặc định)", "Tay phải nắm lại (FIST)", "Sử dụng Vật phẩm / Vũ khí (Item)"),
            ("Hai tay (Mặc định)", "Tay phải mở lòng bàn tay (OPEN_PALM)", "Kích hoạt tăng tốc (Nitro)"),
            ("Một tay (Comfort Mode)", "Nắm bàn tay (FIST)", "Phanh / Giảm tốc (Brake)"),
            ("Một tay (Comfort Mode)", "Chụm ngón trỏ và ngón cái (PINCH)", "Kích hoạt tăng tốc (Nitro)"),
        ],
        col_widths_inches=[1.8, 2.6, 2.0],
    )

    add_h2(doc, "4.4. Hỗ trợ bám đường thông minh (Smart Steering trên RacingLine)")
    add_p(
        doc,
        "Một thách thức lớn khi lái xe bằng webcam là độ trễ cảm nhận không gian khiến người chơi mới dễ đâm vào lề đường khi vào cua gấp. Lớp PoseKartHandInputProvider.cs tích hợp cơ chế Smart Steering (có thể bật/tắt nhanh bằng phím F4) hoạt động dựa trên quỹ đạo tham chiếu RacingLine:",
        first_line_indent_cm=0.6,
    )
    add_rich_bullet(doc, "Vùng tự do trung tâm (freeLaneHalfWidth = 1.8f): ", "Khi xe nằm trong hành lang trung tâm đường đua, hệ thống tôn trọng gần như hoàn toàn góc lái của tay người chơi và chỉ cộng thêm một lượng nhỏ curveFollowAssist = 0.24f theo độ cong khúc cua.")
    add_rich_bullet(doc, "Dự đoán biên đường (boundaryPredictionSeconds = 0.25f): ", "Từ vận tốc hiện tại, hệ thống nội suy vị trí xe sau 0.25 giây. Nếu khoảng lệch ngang tiến gần đến giới hạn hành lang maxCorridorHalfWidth = 3.4f, lực lái điều chỉnh hướng về tâm tăng dần đến tối đa maxBoundaryAssist = 0.92f để giữ xe bám đường mà không tước quyền điều khiển hoàn toàn.")

    add_h2(doc, "4.5. Động lực học xe Arcade, Tự động Drift (Auto-Drift) và Tầng tăng tốc Nitro")
    add_p(
        doc,
        "Khác với mô phỏng vật lý thực tế dễ văng đuôi, CarController.cs điều chỉnh lực bám ngang theo trạng thái chạy thẳng và vào cua (normalVelocityAlignment = 18f khi chạy thẳng, highSpeedCornerAlignment = 11f khi vào cua tốc độ cao). Tốc độ tiến tối đa mặc định trên Scene là 36.11 m/s (khoảng 130 km/h), và khi kích hoạt điều khiển bằng tay có thể áp dụng hệ số handControlMaxSpeedMultiplier = 0.8f nhằm tạo nhịp độ hợp lý với phản xạ thị giác máy tính.",
        first_line_indent_cm=0.6,
    )
    add_p(
        doc,
        "Cơ chế Auto-Drift (auto_drift = true) được xử lý trong hàm UpdateAutoDrift của CarController.cs: khi xe chạy vượt ngưỡng autoDriftTriggerSpeedKmh = 56f và người chơi giữ góc đánh lái vượt autoDriftSteerThreshold = 0.68f liên tục qua độ trễ autoDriftTriggerDelay = 0.16f, xe tự động khóa hướng trượt (lockedDriftDirection) và pha trộn biến driftBlend. Trong trạng thái drift, góc trượt mục tiêu đạt driftSlipAngleDegrees = 24f với độ bám ngang giảm xuống driftVelocityAlignment = 5.5f.",
        first_line_indent_cm=0.6,
    )
    add_p(
        doc,
        "Đồng thời, lớp KartVisualJuice.cs đọc trực tiếp giá trị car.DriftBlend và car.LockedDriftDirection để tạo độ nghiêng thân xe, cú nảy hop nhẹ (hopPunchHeight = 0.07f, hopVibrato = 1) và phát tia lửa theo 3 ngưỡng tốc độ tích tụ (tier1Threshold = 28f, tier2Threshold = 60f, tier3Threshold = 105f). Khi người chơi kích hoạt UseStoredNitro(), game hỗ trợ 4 cấp bứt tốc gồm Single, Double, Perfect và Shockwave.",
        first_line_indent_cm=0.6,
    )

    add_h2(doc, "4.6. Trí tuệ nhân tạo đối thủ (AIRacerBrain) và Vũ khí HomingKartMissile")
    add_p(
        doc,
        "Mỗi xe đối thủ được điều phối bởi AIRacerBrain.cs vận hành như một máy trạng thái hữu hạn gồm 11 trạng thái (AIState enum). AI khai thác dữ liệu từ RacingLine.cs thông qua các phương thức GetLookAheadPoint (lấy điểm nhìn trước theo tốc độ), GetCornerSeverity (đánh giá độ gắt khúc cua để giảm tốc/drift hợp lý) và GetTrackTangent (xác định hướng tiếp tuyến đường đua), kết hợp tính năng Boundary Protection để tránh kẹt tường.",
        first_line_indent_cm=0.6,
    )
    add_p(
        doc,
        "Về phần chiến đấu, vật phẩm tên lửa dẫn đường HomingKartMissile kế thừa NetworkBehaviour trong thư viện Netcode, chạy tính toán quỹ đạo trong FixedUpdate. Tên lửa dùng hàm PredictTargetPosition để đón đầu hướng di chuyển của xe mục tiêu và chuyển sang pha bám sát trực tiếp khi lọt vào khoảng cách terminalGuidanceDistance.",
        first_line_indent_cm=0.6,
    )

    add_h2(doc, "4.7. Đồng bộ trực tuyến với Unity Gaming Services và Netcode")
    add_p(
        doc,
        "Phân hệ mạng sử dụng mô-đun PoseKartOnlineSession.cs kết nối các gói Unity.Services.Core, Unity.Services.Authentication và Unity.Services.Multiplayer. Thông qua giao diện ISession, máy chủ phòng (Host) khởi tạo phiên chơi tối đa maxPlayers = 8 người và nhận lại một mã JoinCode ngắn gọn cho phép bạn bè tham gia nhanh chóng. Tiến trình hoàn thành đường đua và các mốc checkpoint của từng xe được đồng bộ chuẩn xác bằng LapTracker.cs thông qua RegisterCheckpoint(int checkpointIndex) và ApplyNetworkProgress(PoseKartRaceProgressState state).",
        first_line_indent_cm=0.6,
    )


def build_chapter_5(doc):
    add_h1(doc, "Chương 5. Thiết kế giao diện và Trải nghiệm người dùng", page_break=True)

    add_h2(doc, "5.1. Luồng màn hình tổng thể và Chọn phương tiện")
    add_p(
        doc,
        "Giao diện người dùng được thiết kế theo hướng tối giản hóa thao tác chuột khi đã bật webcam. Từ màn hình PoseKart_VehicleSelect.unity, người chơi chọn loại xe và chế độ chơi trước khi tải sang đường đua chính PoseKart_ReferenceIsland.unity hoặc sảnh chờ trực tuyến PoseKart_OnlineLobby.unity.",
        first_line_indent_cm=0.6,
    )
    add_figure_placeholder(
        doc,
        "5.1",
        "Giao diện chọn phương tiện và chế độ chơi trong PoseKart_VehicleSelect.unity.",
        "Chụp toàn màn hình Scene chọn xe trong Game View.",
    )

    add_h2(doc, "5.2. Khung hình Webcam nhúng góc màn hình và HUD thi đấu")
    add_p(
        doc,
        "Trong suốt ván đua, lớp PoseKartHandCameraPreview.cs nhận từng khung hình JPEG định danh PKFG từ cổng UDP 5053 và cập nhật lên thành phần RawImage ở góc màn hình. Thiết kế này giúp người chơi quan sát trực tiếp vị trí bàn tay, đường vô lăng ảo và trạng thái cử chỉ đang được nhận diện ngay trong không gian game mà không bị cửa sổ dòng lệnh hay cửa sổ OpenCV riêng che khuất màn hình.",
        first_line_indent_cm=0.6,
    )
    add_figure_placeholder(
        doc,
        "5.2",
        "Giao diện HUD trong trận đấu kèm khung hình Webcam nhúng góc màn hình ở PoseKart_ReferenceIsland.unity.",
        "Chụp lúc đang cầm lái bằng 2 tay (hoặc 1 tay) có hiển thị khung camera góc màn hình, đồng hồ tốc độ, thanh Nitro và vòng đua.",
    )
    add_figure_placeholder(
        doc,
        "5.3",
        "Hiệu ứng xe vào cua Auto-Drift và kích hoạt Nitro phân tầng.",
        "Chụp xe đang vào cua nghiêng thân kèm tia lửa drift hoặc luồng lửa Nitro.",
    )

    add_h2(doc, "5.3. Sảnh chờ trực tuyến (Online Lobby) và Bảng phím tắt thao tác")
    add_p(
        doc,
        "Màn hình sảnh chờ PoseKart_OnlineLobby.unity cho phép Host tạo phòng nhận mã JoinCode và hiển thị danh sách người chơi đã vào phòng trước khi bắt đầu chặng đua chung. Để tối ưu việc tinh chỉnh tại chỗ trong lúc thử nghiệm, hệ thống cung cấp các phím tắt chuyển tiếp trực tiếp qua cổng UDP 5054:",
        first_line_indent_cm=0.6,
    )
    add_styled_table(
        doc,
        ["Phím tắt", "Nơi xử lý", "Chức năng thực thi"],
        [
            ("F1", "PoseKartHandCameraPreview.cs", "Ẩn hoặc hiện khung xem trước Webcam ở góc màn hình."),
            ("F3", "UDP 5054 -> hand_control.py", "Hiệu chỉnh lại góc 0 độ (Calibrate) theo tư thế tay hiện tại."),
            ("F4", "PoseKartHandInputProvider.cs", "Bật hoặc tắt chế độ hỗ trợ bám đường thông minh (Smart Steering)."),
            ("F5", "UDP 5054 -> hand_control.py", "Đảo chiều hướng đánh lái (Invert steering)."),
            ("F6", "UDP 5054 -> hand_control.py", "Chuyển đổi linh hoạt giữa chế độ lái 2 tay và 1 tay (Comfort Mode)."),
            ("F7", "UDP 5054 -> hand_control.py", "Đặt lại các thông số hiệu chỉnh về trạng thái mặc định (Reset)."),
        ],
        col_widths_inches=[0.9, 2.2, 3.3],
    )
    add_figure_placeholder(
        doc,
        "5.4",
        "Sảnh chờ trực tuyến PoseKart_OnlineLobby.unity hiển thị mã JoinCode và trạng thái kết nối.",
        "Chụp giao diện Create/Join Lobby và hiển thị JoinCode.",
    )


def build_chapter_6(doc):
    add_h1(doc, "Chương 6. Chi tiết cài đặt và Kiểm thử vận hành", page_break=True)

    add_h2(doc, "6.1. Chi tiết cài đặt phân hệ Thị giác máy tính (Python)")
    add_p(
        doc,
        "Thư mục HandTracking/ tổ chức mã nguồn thành các mô-đun độc lập theo chức năng: hand_control.py điều phối vòng lặp đọc camera, suy luận MediaPipe và phát UDP; virtual_steering.py xử lý hình học bàn tay và làm mượt góc lái; gesture_detector.py xác thực cử chỉ theo thời gian; calibration.py nạp và lưu tệp calibration.json.",
        first_line_indent_cm=0.6,
    )
    add_code_block(
        doc,
        "Bảng cấu trúc tệp cấu hình thực tế HandTracking/calibration.json",
        """{
  "dead_zone_deg": 10.5,
  "max_steering_angle_deg": 40.0,
  "steering_smoothing": 0.50,
  "steering_angle_smoothing": 0.55,
  "steering_curve_exponent": 1.15,
  "comfort_mode": false,
  "min_gesture_hold_sec": 0.16,
  "gesture_cooldown_sec": 0.35
}""",
    )
    add_p(
        doc,
        "Trong hand_control.py, hai lớp phụ trợ PreviewStreamer và CommandReceiver hoạt động song song không chặn (non-blocking) với vòng lặp chính: PreviewStreamer thu nhỏ khung hình đã vẽ khung xương tay về kích thước 320x240, mã hóa JPEG rồi gắn tiền tố 4 byte 'PKFG' gửi sang cổng 5053; trong khi CommandReceiver lắng nghe cổng 5054 để tiếp nhận lệnh C, R, I, M, QUIT từ Unity.",
        first_line_indent_cm=0.6,
    )

    add_h2(doc, "6.2. Chi tiết cài đặt phân hệ Vật lý, Hỗ trợ lái và Multiplayer (C#)")
    add_p(
        doc,
        "Trong thư mục Assets/PoseKart/Scripts 1/, mã nguồn C# được phân tách rõ thành 4 nhóm trách nhiệm: HandTracking/ (quản lý tiến trình, nhận UDP, Smart Steering), Vehicle/ (CarController.cs và KartVisualJuice.cs), Race/ (LapTracker.cs, HomingKartMissile.cs), AI/ (RacingLine.cs, AIRacerBrain.cs) cùng lớp quản lý phiên mạng PoseKartOnlineSession.cs.",
        first_line_indent_cm=0.6,
    )
    add_code_block(
        doc,
        "Tóm tắt luồng xử lý cốt lõi trong CarController.cs & PoseKartHandInputProvider.cs",
        """// PoseKartHandInputProvider.cs — Smart Steering tren RacingLine
// freeLaneHalfWidth = 1.8f, maxCorridorHalfWidth = 3.4f
// boundaryPredictionSeconds = 0.25f, curveFollowAssist = 0.24f, maxBoundaryAssist = 0.92f
// Drift => false (loai bo cu chi drift thu cong tu webcam)

// CarController.cs — Tu dong vao cua truot banh (UpdateAutoDrift)
// Kich hoat khi: auto_drift == true, toc do >= autoDriftTriggerSpeedKmh (56f),
// goc lai >= autoDriftSteerThreshold (0.68f), duy tri >= autoDriftTriggerDelay (0.16f).
// Khi vao drift: driftSlipAngleDegrees = 24f, driftVelocityAlignment = 5.5f.
// Tang toc Nitro qua UseStoredNitro(): Single, Double, Perfect, Shockwave.""",
    )

    add_h2(doc, "6.3. Bảng tham số cấu hình thực tế và Kết quả kiểm thử chức năng")
    add_styled_table(
        doc,
        ["Kịch bản kiểm thử", "Điều kiện đầu vào", "Kết quả quan sát & Đánh giá"],
        [
            ("Khởi chạy & Tắt tự động", "Vào Scene đua và thoát Play Mode.", "Launcher mở ẩn tiến trình Python và gửi QUIT qua UDP 5054 khi đóng game."),
            ("Stream Webcam góc màn hình", "Bật webcam qua CAP_DSHOW, chế độ --stream-preview.", "RawImage nhận khung hình PKFG mượt từ cổng 5053; phím F1 bật/tắt đúng."),
            ("Điều khiển 2 tay / 1 tay", "Đổi chế độ bằng phím F6, giữ các cử chỉ 0.16s.", "Chuyển giữa atan2(dy, dx) và Comfort 1 tay tức thì; Nitro/Item/Brake phản hồi chính xác."),
            ("Smart Steering & Auto-Drift", "Đánh lái mạnh trên tốc độ >= 56 km/h.", "Xe tự khóa hướng drift (driftBlend), nghiêng thân + tia lửa, giữ làn trong hành lang 3.4m."),
            ("Chơi mạng Online Lobby", "Host tạo phòng và Client nhập JoinCode.", "Khởi tạo ISession tối đa 8 người, đồng bộ tiến trình checkpoint qua LapTracker."),
        ],
        col_widths_inches=[1.6, 2.0, 2.8],
    )
    add_figure_placeholder(
        doc,
        "6.1",
        "Môi trường phát triển Unity Editor cùng cấu trúc thư mục PoseKart và Console kiểm tra kết nối HandTracking.",
        "Chụp màn hình Unity Editor đang mở Scene PoseKart_ReferenceIsland.unity.",
    )


def build_chapter_7_8(doc):
    add_h1(doc, "Chương 7. Hướng dẫn cài đặt, Đóng gói và Vận hành", page_break=True)

    add_h2(doc, "7.1. Yêu cầu phần cứng và môi trường")
    add_rich_bullet(doc, "Phần cứng: ", "Máy tính chạy Windows, có webcam tích hợp hoặc webcam USB gắn ngoài.")
    add_rich_bullet(doc, "Môi trường phát triển: ", "Unity Engine (phiên bản tương thích dự án, cấu hình URP) để chỉnh sửa/biên dịch; Python kèm thư viện MediaPipe, OpenCV-Python và NumPy nếu chạy từ mã nguồn hand_control.py.")

    add_h2(doc, "7.2. Quy trình vận hành và lưu ý khi nộp bài tập lớn")
    add_rich_bullet(doc, "Chạy trực tiếp trên Unity Editor: ", "Mở một trong các Scene trong ProjectSettings/EditorBuildSettings.asset (bắt đầu từ PoseKart_VehicleSelect.unity) và nhấn Play. Hệ thống tự khởi chạy HandTracking/hand_control.py ở nền.")
    add_rich_bullet(doc, "Đóng gói bản chạy độc lập (Windows Build): ", "Đưa tệp thực thi hand_control.exe vào StreamingAssets/HandTracking/ để người chơi cuối không cần cài đặt môi trường Python thủ công.")
    add_rich_bullet(doc, "Đóng gói mã nguồn và Packages nộp môn học: ", "Có thể xuất gói Unity (.unitypackage) chỉ chứa thư mục Assets/PoseKart và cấu hình liên quan, hoặc lọc sạch thư mục Library/, Temp/, Logs/ trước khi nén nhằm giảm tối đa dung lượng lưu trữ.")

    add_h1(doc, "Chương 8. Đánh giá và Hướng phát triển", page_break=True)

    add_h2(doc, "8.1. Ưu điểm đạt được")
    add_rich_bullet(doc, "Tương tác tự nhiên không cần phần cứng ngoài: ", "Biến webcam laptop thông thường thành bộ điều khiển lái trực quan thông qua MediaPipe HandLandmarker.")
    add_rich_bullet(doc, "Giảm rào cản cho người mới chơi: ", "Nhờ bộ đôi Smart Steering trên RacingLine và Auto-Drift (auto_drift), người chơi dùng tay vẫn bám đường tốt và thực hiện được các pha trượt bánh đẹp mắt mà không bị quá tải cử chỉ.")
    add_rich_bullet(doc, "Kiến trúc tách tiến trình ổn định: ", "Nhúng luồng video 320x240 qua UDP 5053 vào thẳng HUD giúp trải nghiệm liền mạch giữa giao diện game và phản hồi camera.")

    add_h2(doc, "8.2. Hạn chế còn tồn tại")
    add_rich_bullet(doc, "Phụ thuộc điều kiện ánh sáng: ", "Khi môi trường quá tối hoặc ngược sáng mạnh, tỷ lệ mất dấu bàn tay của MediaPipe tăng lên, làm gián đoạn tín hiệu góc lái.")
    add_rich_bullet(doc, "Giới hạn nền tảng WebGL: ", "Do kiến trúc hiện tại sử dụng tiến trình phụ Python/EXE và UDP Socket cục bộ nên trò chơi phù hợp nhất cho bản cài đặt Windows Desktop thay vì chạy trực tiếp trên trình duyệt Web.")

    add_h2(doc, "8.3. Hướng phát triển tiếp theo")
    add_rich_bullet(doc, "Mở rộng đường đua và phương tiện: ", "Bổ sung thêm nhiều bản đồ với bề mặt ma sát khác nhau (đất, băng, nhựa đường) và các bộ kỹ năng nhân vật đa dạng.")
    add_rich_bullet(doc, "Đưa nhận diện tay lên nền Web/MediaPipe JS: ", "Trong trường hợp triển khai lên nền tảng web (như itch.io), có thể chuyển đổi luồng HandLandmarker sang MediaPipe Tasks Vision trên trình duyệt và giao tiếp với Unity WebGL qua jslib bridge.")


def build_chapter_9_and_refs(doc):
    add_h1(doc, "Chương 9. Phân công công việc và Nhật ký thực hiện", page_break=True)

    add_h2(doc, "9.1. Bảng phân công công việc giữa các thành viên")
    add_callout(
        doc,
        "Hướng dẫn cập nhật",
        "Vui lòng điền họ tên thật, MSSV và điều chỉnh lại tỉ lệ đóng góp (%) tương ứng với sự phân chia thực tế của nhóm trước khi xuất PDF nộp báo cáo.",
        fill_hex="EFF6FF",
        border_hex="2563EB",
    )
    add_styled_table(
        doc,
        ["STT", "Họ và tên — MSSV", "Vai trò chính", "Hạng mục công việc phụ trách", "Tỉ lệ (%)"],
        [
            ("1", "[Họ tên SV 1 — MSSV]", "Trưởng nhóm / Thị giác máy tính & Tích hợp", "Xây dựng mô-đun HandTracking (hand_control.py, virtual_steering.py, gesture_detector.py, calibration), giao thức UDP 5052/5053/5054, PoseKartHandCameraPreview và ProcessLauncher.", "[...%]"),
            ("2", "[Họ tên SV 2 — MSSV]", "Lập trình Gameplay, Vật lý & AI", "Phát triển CarController (Auto-Drift, Nitro), Smart Steering trên RacingLine, hiệu ứng KartVisualJuice, AIRacerBrain (11 trạng thái) và HomingKartMissile.", "[...%]"),
            ("3", "[Họ tên SV 3 — MSSV]", "Multiplayer, Thiết kế Scene & UI/UX", "Xây dựng sảnh chờ PoseKart_OnlineLobby (UGS Multiplayer, JoinCode), hệ thống LapTracker đồng bộ mạng, thiết kế Scene PoseKart_VehicleSelect, PoseKart_ReferenceIsland, kiểm thử & tổng hợp báo cáo/slide.", "[...%]"),
        ],
        col_widths_inches=[0.5, 1.5, 1.3, 2.4, 0.7],
        align_cols=[WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.CENTER],
    )

    add_h2(doc, "9.2. Nhật ký quá trình thực hiện dự án")
    add_styled_table(
        doc,
        ["Giai đoạn", "Nội dung công việc chính đã hoàn thành", "Kết quả / Sản phẩm"],
        [
            ("Giai đoạn 1", "Khảo sát đề tài, thiết lập Unity project (URP) và dựng đường đua thử nghiệm trên PoseKart_ReferenceIsland.", "Khung Scene đua xe và CarController cơ bản."),
            ("Giai đoạn 2", "Cài đặt MediaPipe HandLandmarker, giải thuật vô lăng ảo và giao tiếp UDP 5052 sang Unity.", "Điều khiển được xe bằng cử chỉ 2 tay."),
            ("Giai đoạn 3", "Bổ sung hệ thống AI đối thủ (AIRacerBrain), đường RacingLine, vật phẩm HomingKartMissile và hiệu ứng KartVisualJuice.", "Vòng lặp gameplay hoàn chỉnh với AI và vũ khí."),
            ("Giai đoạn 4", "Tích hợp chơi mạng trực tuyến PoseKartOnlineSession (UGS Multiplayer + Netcode) và đồng bộ LapTracker.", "Tạo phòng và đua trực tuyến qua JoinCode."),
            ("Giai đoạn 5", "Tối ưu UX: nhúng camera góc màn hình (UDP 5053/5054), chế độ 1 tay Comfort, Smart Steering và Auto-Drift.", "Bản hoàn thiện dễ lái, ổn định khi thi đấu."),
            ("Giai đoạn 6", "Kiểm thử toàn diện, đóng gói tài liệu/packages, quay video demo và hoàn thiện báo cáo + slide.", "Sản phẩm hoàn chỉnh sẵn sàng báo cáo."),
        ],
        col_widths_inches=[1.1, 3.3, 2.0],
    )

    add_h1(doc, "Tài liệu tham khảo", page_break=True)
    refs = [
        "[1] Google AI for Developers, \"Hand landmarks detection guide (MediaPipe Tasks Vision)\", Google MediaPipe Documentation. [Trực tuyến]. Địa chỉ: https://ai.google.dev/edge/mediapipe/solutions/vision/hand_landmarker",
        "[2] OpenCV Team, \"OpenCV: Open Source Computer Vision Library — VideoCapture & Image Encoding Documentation\". [Trực tuyến]. Địa chỉ: https://docs.opencv.org/",
        "[3] Unity Technologies, \"Unity Manual — Physics, Input System, and Universal Render Pipeline (URP)\". [Trực tuyến]. Địa chỉ: https://docs.unity3d.com/",
        "[4] Unity Technologies, \"Unity Netcode for GameObjects & Unity Gaming Services (UGS) Multiplayer SDK Documentation\". [Trực tuyến]. Địa chỉ: https://docs.unity.com/ugs/",
        "[5] I. Millington and J. Funge, \"Artificial Intelligence for Games\", 3rd ed., CRC Press / Morgan Kaufmann, 2019 (Tham khảo kiến trúc máy trạng thái hữu hạn và bám đường cho AI).",
    ]
    for r in refs:
        add_p(doc, r, size=11.5, align=WD_ALIGN_PARAGRAPH.LEFT, space_after=6, line_spacing=1.25)


def main():
    doc = docx.Document()

    section = doc.sections[0]
    section.page_width = Cm(21.0)
    section.page_height = Cm(29.7)
    section.top_margin = Cm(2.0)
    section.bottom_margin = Cm(2.0)
    section.left_margin = Cm(2.5)
    section.right_margin = Cm(2.0)
    section.different_first_page_header_footer = True

    normal_style = doc.styles["Normal"]
    normal_style.font.name = FONT_BODY
    normal_style.font.size = Pt(12)

    build_cover_page(doc)
    setup_headers_footers(section)
    build_front_matter(doc)
    build_chapter_1_2(doc)
    build_chapter_3(doc)
    build_chapter_4(doc)
    build_chapter_5(doc)
    build_chapter_6(doc)
    build_chapter_7_8(doc)
    build_chapter_9_and_refs(doc)

    output_path = "BAO_CAO_DO_AN_POSEKART.docx"
    doc.save(output_path)
    print(f"Successfully generated: {os.path.abspath(output_path)}")


if __name__ == "__main__":
    main()
