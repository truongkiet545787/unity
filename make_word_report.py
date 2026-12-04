# -*- coding: utf-8 -*-
"""
Generator for PoseKart Course Project Report (BAO_CAO_DO_AN_POSEKART.docx)
Tailored for:
- Trường Đại học Công Nghiệp TP.HCM (IUH) - Khoa Công nghệ Thông tin
- Môn học: Công nghệ mới trong phát triển ứng dụng CNTT
- Lớp: DHKHMT19ATT | Nhóm 2 | GVHD: Nguyễn Ngọc Lễ
- Target length: ~20 pages (concise, accessible, screenshot-only figures, no UML/UseCase diagrams)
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

COLOR_IUH_BLUE = RGBColor(21, 67, 138)
COLOR_DARK_BLUE = RGBColor(15, 45, 92)
COLOR_TEXT_DARK = RGBColor(24, 24, 27)
COLOR_MUTED = RGBColor(100, 116, 139)
COLOR_PLACEHOLDER = RGBColor(180, 83, 9)


class ReportTracker:
    def __init__(self):
        self.figures = []
        self.tables = []
        self.toc_items = []


def set_run_font(run, font_name=FONT_BODY, size_pt=12.5, bold=False, italic=False, color=COLOR_TEXT_DARK):
    run.font.name = font_name
    rPr = run._element.get_or_add_rPr()
    rFonts = rPr.find(qn("w:rFonts"))
    if rFonts is None:
        rFonts = OxmlElement("w:rFonts")
        rPr.insert(0, rFonts)
    for attr in ("w:ascii", "w:hAnsi", "w:cs", "w:eastAsia"):
        rFonts.set(qn(attr), font_name)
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
    tcPr.append(parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>'))


def set_cell_margins(cell, top=80, bottom=80, left=105, right=105):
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


def set_table_borders(table, color="64748B", sz="4", val="single"):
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


def add_paragraph_bottom_border(paragraph, color="15438A", sz="8"):
    pPr = paragraph._p.get_or_add_pPr()
    pPr.append(
        parse_xml(
            f'<w:pBdr {nsdecls("w")}>'
            f'<w:bottom w:val="single" w:sz="{sz}" w:space="4" w:color="{color}"/>'
            f'</w:pBdr>'
        )
    )


def add_paragraph_top_border(paragraph, color="CBD5E1", sz="6"):
    pPr = paragraph._p.get_or_add_pPr()
    pPr.append(
        parse_xml(
            f'<w:pBdr {nsdecls("w")}>'
            f'<w:top w:val="single" w:sz="{sz}" w:space="4" w:color="{color}"/>'
            f'</w:pBdr>'
        )
    )


def add_word_field(paragraph, field_name, font_size=10, color=COLOR_MUTED):
    for kind, text_val in [("begin", None), ("instr", f" {field_name} "), ("separate", None), ("val", "1"), ("end", None)]:
        run = paragraph.add_run()
        set_run_font(run, FONT_BODY, font_size, color=color)
        if kind in ("begin", "separate", "end"):
            fld = OxmlElement("w:fldChar")
            fld.set(qn("w:fldCharType"), kind)
            run._r.append(fld)
        elif kind == "instr":
            instr = OxmlElement("w:instrText")
            instr.set(qn("xml:space"), "preserve")
            instr.text = text_val
            run._r.append(instr)
        else:
            run.text = text_val


def add_p(doc, text, bold=False, italic=False, size=12.5, color=COLOR_TEXT_DARK,
          align=WD_ALIGN_PARAGRAPH.JUSTIFY, space_after=5, space_before=0,
          line_spacing=1.28, first_line_indent_cm=0.0):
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


def add_bullet(doc, lead_bold, body_text, size=12):
    p = doc.add_paragraph(style="List Bullet")
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.line_spacing = 1.25
    if lead_bold:
        r1 = p.add_run(lead_bold)
        set_run_font(r1, FONT_BODY, size, bold=True, color=COLOR_DARK_BLUE)
    r2 = p.add_run(body_text)
    set_run_font(r2, FONT_BODY, size, bold=False, color=COLOR_TEXT_DARK)
    return p


def add_chapter(doc, tracker, title, page_break=True):
    if page_break:
        doc.add_page_break()
    tracker.toc_items.append((title, 1))
    p = doc.add_paragraph(style="Heading 1")
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(10)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(title.upper())
    set_run_font(r, FONT_BODY, 15.5, bold=True, color=COLOR_IUH_BLUE)
    add_paragraph_bottom_border(p, color="15438A", sz="10")
    return p


def add_sec_sub(doc, tracker, title):
    tracker.toc_items.append((title, 2))
    p = doc.add_paragraph(style="Heading 2")
    p.paragraph_format.space_before = Pt(11)
    p.paragraph_format.space_after = Pt(5)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(title)
    set_run_font(r, FONT_BODY, 13, bold=True, color=COLOR_DARK_BLUE)
    return p


def add_sec_leaf(doc, title):
    p = doc.add_paragraph(style="Heading 3")
    p.paragraph_format.space_before = Pt(7)
    p.paragraph_format.space_after = Pt(3)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(title)
    set_run_font(r, FONT_BODY, 12, bold=True, italic=False, color=COLOR_TEXT_DARK)
    return p


def add_callout(doc, title, text, fill_hex="EFF6FF", border_hex="15438A"):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    cell.width = Inches(6.4)
    set_cell_background(cell, fill_hex)
    set_cell_margins(cell, top=90, bottom=90, left=140, right=130)
    tcPr = cell._tc.get_or_add_tcPr()
    tcPr.append(
        parse_xml(
            f'<w:tcBorders {nsdecls("w")}>'
            f'<w:top w:val="none"/><w:right w:val="none"/><w:bottom w:val="none"/>'
            f'<w:left w:val="single" w:sz="20" w:space="0" w:color="{border_hex}"/>'
            f'</w:tcBorders>'
        )
    )
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.2
    rt = p.add_run(title + ": ")
    set_run_font(rt, FONT_BODY, 11.5, bold=True, color=COLOR_DARK_BLUE)
    rb = p.add_run(text)
    set_run_font(rb, FONT_BODY, 11.5, bold=False, color=COLOR_TEXT_DARK)
    doc.add_paragraph().paragraph_format.space_after = Pt(4)


def add_code_block(doc, caption, code_text):
    cap = doc.add_paragraph()
    cap.paragraph_format.space_before = Pt(5)
    cap.paragraph_format.space_after = Pt(2)
    cap.paragraph_format.keep_with_next = True
    rc = cap.add_run(caption)
    set_run_font(rc, FONT_BODY, 10.5, bold=True, italic=True, color=COLOR_MUTED)

    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    cell.width = Inches(6.4)
    set_cell_background(cell, "F8FAFC")
    set_cell_margins(cell, top=85, bottom=85, left=120, right=120)
    set_cell_borders(cell, color="CBD5E1", sz="6", val="single")
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.12
    r = p.add_run(code_text.strip())
    set_run_font(r, FONT_MONO, 9.0, color=COLOR_TEXT_DARK)
    doc.add_paragraph().paragraph_format.space_after = Pt(4)


def add_screenshot_placeholder(doc, tracker, caption, capture_hint):
    fig_idx = len(tracker.figures) + 1
    full_label = f"Hình {fig_idx}: {caption}"
    tracker.figures.append(full_label)

    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    cell.width = Inches(6.2)
    cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
    set_cell_background(cell, "FFFBEB")
    set_cell_margins(cell, top=220, bottom=220, left=150, right=150)
    set_cell_borders(cell, color="D97706", sz="8", val="dashed")

    p1 = cell.paragraphs[0]
    p1.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p1.paragraph_format.space_after = Pt(4)
    r1 = p1.add_run(f"[DÁN ẢNH CHỤP MÀN HÌNH GAME — HÌNH {fig_idx}]")
    set_run_font(r1, FONT_BODY, 11.5, bold=True, color=COLOR_PLACEHOLDER)

    p2 = cell.add_paragraph()
    p2.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p2.paragraph_format.space_after = Pt(2)
    r2 = p2.add_run(f"Gợi ý góc chụp: {capture_hint}")
    set_run_font(r2, FONT_BODY, 10.5, italic=True, color=COLOR_MUTED)

    cap = doc.add_paragraph()
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.space_before = Pt(4)
    cap.paragraph_format.space_after = Pt(8)
    rc = cap.add_run(full_label)
    set_run_font(rc, FONT_BODY, 11.5, bold=True, italic=True, color=COLOR_DARK_BLUE)


def add_numbered_table(doc, tracker, caption, headers, rows, col_widths_inches=None, align_cols=None):
    tbl_idx = len(tracker.tables) + 1
    full_label = f"Bảng {tbl_idx}: {caption}"
    tracker.tables.append(full_label)

    cap = doc.add_paragraph()
    cap.alignment = WD_ALIGN_PARAGRAPH.LEFT
    cap.paragraph_format.space_before = Pt(6)
    cap.paragraph_format.space_after = Pt(3)
    cap.paragraph_format.keep_with_next = True
    rc = cap.add_run(full_label)
    set_run_font(rc, FONT_BODY, 11.5, bold=True, italic=True, color=COLOR_DARK_BLUE)

    tbl = doc.add_table(rows=1 + len(rows), cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(tbl, color="64748B", sz="4", val="single")

    for c_idx, h_text in enumerate(headers):
        cell = tbl.rows[0].cells[c_idx]
        if col_widths_inches:
            cell.width = Inches(col_widths_inches[c_idx])
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        set_cell_background(cell, "15438A")
        set_cell_margins(cell, top=75, bottom=75, left=85, right=85)
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(0)
        r = p.add_run(h_text)
        set_run_font(r, FONT_BODY, 11, bold=True, color=RGBColor(255, 255, 255))

    for r_idx, row_data in enumerate(rows):
        bg = "F8FAFC" if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, val in enumerate(row_data):
            cell = tbl.rows[r_idx + 1].cells[c_idx]
            if col_widths_inches:
                cell.width = Inches(col_widths_inches[c_idx])
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            set_cell_background(cell, bg)
            set_cell_margins(cell, top=65, bottom=65, left=85, right=85)
            p = cell.paragraphs[0]
            p.alignment = align_cols[c_idx] if align_cols else WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.15
            r = p.add_run(str(val))
            set_run_font(r, FONT_BODY, 10.5, bold=(c_idx == 0), color=COLOR_TEXT_DARK)

    doc.add_paragraph().paragraph_format.space_after = Pt(6)
    return tbl


def build_cover_page(doc):
    add_p(
        doc,
        "TRƯỜNG ĐẠI HỌC CÔNG NGHIỆP TP. HCM\nKHOA CÔNG NGHỆ THÔNG TIN",
        bold=True,
        size=13.5,
        color=COLOR_IUH_BLUE,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_after=4,
        line_spacing=1.3,
    )
    add_p(
        doc,
        "--------------------------------",
        bold=True,
        size=12,
        color=COLOR_IUH_BLUE,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_after=14,
    )

    logo_candidate = None
    for candidate in ("iuh_logo.png", "logo_iuh.png", "logo.png"):
        if os.path.exists(candidate):
            logo_candidate = candidate
            break

    if logo_candidate:
        p_logo = doc.add_paragraph()
        p_logo.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p_logo.paragraph_format.space_before = Pt(6)
        p_logo.paragraph_format.space_after = Pt(14)
        p_logo.add_run().add_picture(logo_candidate, width=Inches(3.2))
    else:
        tbl_logo = doc.add_table(rows=1, cols=1)
        tbl_logo.alignment = WD_TABLE_ALIGNMENT.CENTER
        c_logo = tbl_logo.cell(0, 0)
        c_logo.width = Inches(3.4)
        set_cell_background(c_logo, "F8FAFC")
        set_cell_margins(c_logo, top=160, bottom=160, left=100, right=100)
        set_cell_borders(c_logo, color="94A3B8", sz="6", val="dashed")
        pl = c_logo.paragraphs[0]
        pl.alignment = WD_ALIGN_PARAGRAPH.CENTER
        rl = pl.add_run("[CHÈN LOGO TRƯỜNG ĐH CÔNG NGHIỆP TP.HCM\n(Hoặc đặt file iuh_logo.png vào d:\\unity)]")
        set_run_font(rl, FONT_BODY, 10.5, bold=True, color=COLOR_MUTED)

    add_p(
        doc,
        "BÁO CÁO ĐỒ ÁN MÔN HỌC",
        bold=True,
        size=16,
        color=COLOR_DARK_BLUE,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_before=16,
        space_after=4,
    )
    add_p(
        doc,
        "MÔN: CÔNG NGHỆ MỚI TRONG PHÁT TRIỂN ỨNG DỤNG CNTT",
        bold=True,
        size=12.5,
        color=COLOR_TEXT_DARK,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_after=16,
    )

    tbl_topic = doc.add_table(rows=1, cols=1)
    tbl_topic.alignment = WD_TABLE_ALIGNMENT.CENTER
    ct = tbl_topic.cell(0, 0)
    ct.width = Inches(6.2)
    set_cell_background(ct, "F1F5F9")
    set_cell_margins(ct, top=130, bottom=130, left=150, right=150)
    set_cell_borders(ct, color="15438A", sz="10", val="single")
    pt = ct.paragraphs[0]
    pt.alignment = WD_ALIGN_PARAGRAPH.CENTER
    pt.paragraph_format.space_after = Pt(2)
    rt = pt.add_run(
        "ĐỀ TÀI: POSEKART\n"
        "XÂY DỰNG GAME ĐUA XE ARCADE 3D TƯƠNG TÁC QUA THỊ GIÁC MÁY TÍNH\n"
        "VÀ HỖ TRỢ CHƠI MẠNG TRỰC TUYẾN"
    )
    set_run_font(rt, FONT_BODY, 13.5, bold=True, color=COLOR_IUH_BLUE)

    meta_block = [
        ("GV hướng dẫn:", "Nguyễn Ngọc Lễ"),
        ("Lớp:", "DHKHMT19ATT"),
        ("SV thực hiện:", "Nhóm 2"),
    ]
    sp = doc.add_paragraph()
    sp.paragraph_format.space_after = Pt(8)
    for k, v in meta_block:
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_before = Pt(2)
        p.paragraph_format.space_after = Pt(2)
        rk = p.add_run(k + " ")
        set_run_font(rk, FONT_BODY, 12.5, bold=True, color=COLOR_DARK_BLUE)
        rv = p.add_run(v)
        set_run_font(rv, FONT_BODY, 12.5, bold=False, color=COLOR_TEXT_DARK)

    add_p(
        doc,
        "Thành viên nhóm:",
        bold=True,
        size=12,
        color=COLOR_DARK_BLUE,
        align=WD_ALIGN_PARAGRAPH.LEFT,
        space_before=10,
        space_after=4,
    )

    members = [
        ("[MSSV 1]", "[Họ và tên SV 1]", "[Nhóm trưởng / Thị giác máy tính & UDP]"),
        ("[MSSV 2]", "[Họ và tên SV 2]", "[Vật lý xe, Smart Steering & AI]"),
        ("[MSSV 3]", "[Họ và tên SV 3]", "[Multiplayer, Giao diện UI & Kiểm thử]"),
        ("[MSSV 4]", "[Họ và tên SV 4 (nếu có)]", "[Hỗ trợ Scene, VFX & Báo cáo/Slide]"),
    ]
    tbl_mem = doc.add_table(rows=1 + len(members), cols=3)
    tbl_mem.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(tbl_mem, color="64748B", sz="4", val="single")
    widths = [1.3, 2.4, 2.7]
    for idx, hdr in enumerate(["MSSV", "Họ và tên", "Vai trò"]):
        c = tbl_mem.rows[0].cells[idx]
        c.width = Inches(widths[idx])
        set_cell_background(c, "15438A")
        set_cell_margins(c, top=65, bottom=65, left=85, right=85)
        p = c.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(0)
        r = p.add_run(hdr)
        set_run_font(r, FONT_BODY, 11.5, bold=True, color=RGBColor(255, 255, 255))

    for r_i, row_vals in enumerate(members):
        for c_i, val in enumerate(row_vals):
            c = tbl_mem.rows[r_i + 1].cells[c_i]
            c.width = Inches(widths[c_i])
            set_cell_margins(c, top=60, bottom=60, left=85, right=85)
            p = c.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER if c_i == 0 else WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_after = Pt(0)
            r = p.add_run(val)
            set_run_font(r, FONT_BODY, 11.5, color=COLOR_TEXT_DARK)

    add_p(
        doc,
        "Thành phố Hồ Chí Minh, Tháng 12 Năm 2026",
        bold=True,
        italic=True,
        size=12.5,
        color=COLOR_DARK_BLUE,
        align=WD_ALIGN_PARAGRAPH.CENTER,
        space_before=24,
        space_after=0,
    )


def setup_headers_footers(section):
    hp = section.header.paragraphs[0]
    hp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    hp.paragraph_format.space_after = Pt(4)
    hr = hp.add_run("ĐH Công Nghiệp TP.HCM — Lớp DHKHMT19ATT — Nhóm 2  |  Đề tài: PoseKart")
    set_run_font(hr, FONT_BODY, 9.5, italic=True, color=COLOR_MUTED)
    add_paragraph_bottom_border(hp, color="15438A", sz="6")

    fp = section.footer.paragraphs[0]
    fp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    fp.paragraph_format.space_before = Pt(4)
    add_paragraph_top_border(fp, color="CBD5E1", sz="6")
    fr1 = fp.add_run("Môn: Công nghệ mới trong phát triển ứng dụng CNTT   |   Trang ")
    set_run_font(fr1, FONT_BODY, 9.5, color=COLOR_MUTED)
    add_word_field(fp, "PAGE", font_size=9.5, color=COLOR_MUTED)
    fr2 = fp.add_run(" / ")
    set_run_font(fr2, FONT_BODY, 9.5, color=COLOR_MUTED)
    add_word_field(fp, "NUMPAGES", font_size=9.5, color=COLOR_MUTED)


def build_chapter_1(doc, tracker):
    add_chapter(doc, tracker, "CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI", page_break=True)

    add_sec_sub(doc, tracker, "1.1. Bối cảnh và Lý do chọn đề tài")
    add_p(
        doc,
        "Cùng với sự phát triển của Thị giác máy tính (Computer Vision) và các mô hình học sâu gọn nhẹ trên CPU, xu hướng Giao diện tương tác tự nhiên (Natural User Interface — NUI) đang dần mở rộng từ nghiên cứu sang các ứng dụng giải trí thực tế. Thay vì buộc người dùng phải lệ thuộc vào bàn phím cứng nhắc hay các bộ vô lăng chơi game đắt tiền, ta hoàn toàn có thể tận dụng chiếc webcam sẵn có trên laptop để biến đôi bàn tay thành vô lăng điều khiển trực tiếp theo thời gian thực.",
        first_line_indent_cm=0.6,
    )
    add_p(
        doc,
        "Xuất phát từ định hướng môn học \"Công nghệ mới trong phát triển ứng dụng CNTT\", nhóm thực hiện đề tài PoseKart — một trò chơi đua xe Arcade 3D được phát triển trên Unity Engine, kết hợp đồng thời nhiều công nghệ hiện đại: nhận diện khớp bàn tay MediaPipe, truyền thông đa tiến trình qua UDP Socket độ trễ thấp, thuật toán trợ lái giữ làn thông minh (Smart Steering), tự động trượt bánh (Auto-Drift), AI đối thủ và dịch vụ chơi mạng đám mây Unity Gaming Services.",
        first_line_indent_cm=0.6,
    )

    add_sec_sub(doc, tracker, "1.2. Mục tiêu và Phạm vi của sản phẩm")
    add_bullet(doc, "Điều khiển trực quan qua Webcam: ", "Người chơi có thể lái xe bằng 2 tay (như cầm vô lăng thật) hoặc 1 tay (chế độ Comfort Mode) mà không cần mua thiết bị ngoại vi, đồng thời vẫn hỗ trợ song song bàn phím truyền thống.")
    add_bullet(doc, "Trải nghiệm lái dễ làm quen nhưng vẫn mang chất Arcade: ", "Tích hợp hỗ trợ bám đường thông minh (Smart Steering), tự động drift vào cua (Auto-Drift) và hệ thống tăng tốc Nitro 4 tầng để người chơi bằng tay không bị văng lề hay hụt nhịp so với bàn phím.")
    add_bullet(doc, "Hệ sinh thái đua xe đầy đủ: ", "Hỗ trợ chọn xe, đua đơn với dàn AI thông minh, sử dụng vật phẩm chiến đấu (tên lửa dẫn đường, bẫy chuối, dầu trơn, khiên) và chơi mạng trực tuyến tối đa 8 người thông qua JoinCode.")

    add_sec_sub(doc, tracker, "1.3. Các công nghệ mới được áp dụng")
    add_numbered_table(
        doc,
        tracker,
        "Tổng hợp các công nghệ và thư viện sử dụng trong PoseKart",
        ["Công nghệ / Nền tảng", "Phạm vi ứng dụng trong PoseKart", "Lý do lựa chọn"],
        [
            ("Unity Engine & URP (C#)", "Toàn bộ đồ họa 3D, vật lý Rigidbody, đường đua, VFX, HUD và vòng lặp game.", "Hệ sinh thái game mạnh mẽ, dễ tích hợp vật lý Arcade, hệ thống hạt và Netcode."),
            ("MediaPipe HandLandmarker (Python)", "Phát hiện 21 điểm khớp (landmarks) của bàn tay theo thời gian thực trên CPU.", "Độ chính xác cao, tốc độ nhanh trên webcam laptop phổ thông mà không cần GPU rời."),
            ("OpenCV (cv2)", "Đọc luồng webcam qua DirectShow (CAP_DSHOW), vẽ khung tay trực quan và nén ảnh JPEG.", "Ổn định trên Windows, độ trễ mở camera thấp, hỗ trợ nén JPEG nhẹ cho UDP preview."),
            ("UDP Sockets (3 kênh 5052/5053/5054)", "Truyền tín hiệu lái JSON, stream ảnh webcam 320x240 và lệnh hiệu chỉnh giữa Python – Unity.", "Không chặn luồng dựng hình (non-blocking), độ trễ cực thấp cho ứng dụng thời gian thực."),
            ("Unity Gaming Services & NGO", "Xác thực ẩn danh, tạo/tham gia phiên Multiplayer (ISession + JoinCode) tối đa 8 người.", "Triển khai chơi mạng P2P/Relay nhanh chóng mà không phải tự dựng máy chủ riêng."),
        ],
        col_widths_inches=[1.7, 2.5, 2.2],
    )


def build_chapter_2(doc, tracker):
    add_chapter(doc, tracker, "CHƯƠNG 2: KIẾN TRÚC HỆ THỐNG VÀ CƠ CHẾ CỐT LÕI", page_break=True)

    add_sec_sub(doc, tracker, "2.1. Kết nối đa tiến trình Unity – Python và Webcam nhúng góc màn hình")
    add_p(
        doc,
        "Một bài toán khó khi đưa AI Python vào game Unity là tránh làm đứng khung hình 3D khi suy luận thị giác máy tính. Thay vì nhúng trực tiếp Python vào Unity, PoseKart tách phần nhận diện bàn tay thành tiến trình chạy nền độc lập. Khi người chơi bắt đầu trận đua, thành phần PoseKartHandTrackingProcessLauncher.cs tự động khởi chạy hand_control.exe (trong bản đóng gói StreamingAssets/HandTracking/) hoặc hand_control.py (trong lúc phát triển) ở trạng thái ẩn cửa sổ với tham số --no-window --stream-preview.",
        first_line_indent_cm=0.6,
    )
    add_p(
        doc,
        "Hai tiến trình trao đổi liên tục thông qua 3 cổng UDP cục bộ (localhost) tách biệt nhiệm vụ:",
        first_line_indent_cm=0.6,
    )
    add_numbered_table(
        doc,
        tracker,
        "Phân chia 3 kênh giao tiếp UDP giữa Python và Unity",
        ["Cổng UDP", "Chiều truyền", "Thành phần xử lý", "Nội dung & Mục đích"],
        [
            ("5052", "Python -> Unity", "hand_control.py -> PoseKartHandInputProvider.cs", "Gửi gói tin JSON chứa góc lái đã chuẩn hóa, trạng thái Phanh, mã sự kiện Item và Nitro."),
            ("5053", "Python -> Unity", "PreviewStreamer -> PoseKartHandCameraPreview.cs", "Stream khung ảnh JPEG 320x240 kèm 4 byte header 'PKFG' để hiển thị trực tiếp lên RawImage góc màn hình HUD."),
            ("5054", "Unity -> Python", "CameraPreview / Launcher -> CommandReceiver", "Gửi lệnh điều khiển một chiều từ phím tắt game: C (Calibrate), R (Reset), I (Invert), M (đổi 1–2 tay) và QUIT (tắt tiến trình khi thoát)."),
        ],
        col_widths_inches=[0.9, 1.2, 2.0, 2.3],
        align_cols=[WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT],
    )

    add_sec_sub(doc, tracker, "2.2. Nhận diện bàn tay, Vô lăng ảo và Cử chỉ điều khiển")
    add_p(
        doc,
        "Từ 21 điểm mốc khớp tay do MediaPipe HandLandmarker trả về, mô-đun virtual_steering.py không lấy đầu ngón tay (vốn hay rung khi co duỗi) mà tính tâm lòng bàn tay (calculate_palm_center). Đồng thời, cơ chế Player Lock giúp lọc và bám theo cặp bàn tay chính ở trung tâm khung hình, tránh nhận nhầm nếu có người khác đi ngang phía sau.",
        first_line_indent_cm=0.6,
    )
    add_bullet(doc, "Chế độ 2 tay (Mặc định): ", "Góc xoay vô lăng được tính từ độ dốc giữa hai tâm lòng bàn tay qua công thức atan2(dy, dx), cho cảm giác cầm lái giống vô lăng thật.")
    add_bullet(doc, "Chế độ 1 tay (Comfort Mode): ", "Khi bật bằng phím F6, người chơi chỉ cần đưa một tay qua trái hoặc phải so với vị trí chuẩn để đánh lái, giảm mỏi tay khi chơi lâu.")
    add_bullet(doc, "Chống rung và chuẩn hóa độ nhạy (calibration.json): ", "Góc thô đi qua vùng chết dead_zone_deg = 10.5° (chạy thẳng không bị lắc), chuẩn hóa tới biên max_steering_angle_deg = 40.0°, uốn phi tuyến theo số mũ steering_curve_exponent = 1.15 và lọc mượt EMA hai tầng (0.50 / 0.55).")

    add_p(
        doc,
        "Về phần cử chỉ (gesture_detector.py), hệ thống đã loại bỏ cử chỉ drift thủ công (drift = False) để nhường phần vào cua cho Auto-Drift, đồng thời tách hoàn toàn trạng thái nắm vô lăng tự nhiên khỏi các cử chỉ hành động để tránh bấm nhầm. Mọi cử chỉ hành động đều cần giữ tối thiểu min_gesture_hold_sec = 0.16s và giãn cách gesture_cooldown_sec = 0.35s:",
        first_line_indent_cm=0.6,
    )
    add_numbered_table(
        doc,
        tracker,
        "Bảng cử chỉ điều khiển bằng tay tối ưu chống bấm nhầm trong PoseKart",
        ["Chế độ điều khiển", "Tư thế bàn tay nhận diện", "Chức năng trong game"],
        [
            ("Hai tay (Mặc định)", "Cầm lái tự nhiên (GRIP / FIST)", "Lái vô lăng mượt (không kích hoạt nhầm hành động)"),
            ("Hai tay (Mặc định)", "Cả hai tay đều xòe mở (OPEN_PALM)", "Phanh / Giảm tốc (Brake)"),
            ("Hai tay (Mặc định)", "Xòe 1 trong 2 tay (OPEN_PALM 1 bên)", "Kích hoạt tăng tốc (Nitro)"),
            ("Hai tay (Mặc định)", "Giơ 1 ngón trỏ ở 1 trong 2 tay (INDEX_POINT)", "Sử dụng Vật phẩm / Vũ khí (Item)"),
            ("Một tay (Comfort Mode)", "Nắm chặt tay (FIST)", "Phanh / Giảm tốc (Brake)"),
            ("Một tay (Comfort Mode)", "Giơ 1 ngón trỏ (INDEX_POINT)", "Kích hoạt tăng tốc (Nitro)"),
            ("Một tay (Comfort Mode)", "Giơ 2 ngón chữ V (V_SIGN)", "Sử dụng Vật phẩm / Vũ khí (Item)"),
        ],
        col_widths_inches=[1.7, 2.7, 2.0],
    )

    add_sec_sub(doc, tracker, "2.3. Cơ chế trợ lái Smart Steering, Tự động Drift và Nitro 4 tầng")
    add_bullet(
        doc,
        "Hỗ trợ bám đường thông minh (Smart Steering — bật/tắt bằng F4): ",
        "Trong PoseKartHandInputProvider.cs, vị trí hiện tại và vị trí dự đoán sau boundaryPredictionSeconds = 0.25s được chiếu lên quỹ đạo RacingLine. Trong hành lang trung tâm ±1.8m (freeLaneHalfWidth), xe hoàn toàn theo ý tay lái người chơi (chỉ phụ nhẹ curveFollowAssist = 0.24f theo độ cong). Khi xe có xu hướng lao gần biên hành lang ±3.4m (maxCorridorHalfWidth), thuật toán tự động pha thêm lực lái kéo về làn đường (tối đa maxBoundaryAssist = 0.92f). Ngoài ra, tốc độ thường khi dùng tay được nhân với hệ số handControlMaxSpeedMultiplier = 0.8f giúp người chơi kiểm soát góc cua dễ dàng hơn.",
    )
    add_bullet(
        doc,
        "Tự động Drift (Auto-Drift): ",
        "Trong CarController.cs, khi bật auto_drift = true, hễ xe chạy từ 56 km/h trở lên (autoDriftTriggerSpeedKmh = 56f) và người chơi bẻ lái sâu đạt ngưỡng 0.68 (autoDriftSteerThreshold) liên tục 0.16s, hàm UpdateAutoDrift tự động khóa hướng trượt (lockedDriftDirection) với góc trượt driftSlipAngleDegrees = 24°. Lúc này KartVisualJuice đồng bộ nghiêng thân xe, tạo cú nảy hop nhỏ (0.07m) và bắn tia lửa theo 3 ngưỡng tốc độ tích lũy (28f, 60f, 105f).",
    )
    add_bullet(
        doc,
        "Hệ thống Nitro 4 cấp (UseStoredNitro): ",
        "Người chơi tích trữ năng lượng Nitro khi drift hoặc bay trên không và kích hoạt tuần tự các cấp độ Single, Double, Perfect hoặc Shockwave kèm hiệu ứng tăng tốc và mở rộng góc nhìn camera.",
    )

    add_sec_sub(doc, tracker, "2.4. Đối thủ AI, Vật phẩm chiến đấu và Multiplayer trực tuyến")
    add_bullet(doc, "AI đối thủ (AIRacerBrain.cs): ", "Vận hành dựa trên máy trạng thái hữu hạn 11 trạng thái (AIState), liên tục đọc điểm nhìn trước (GetLookAheadPoint), độ gắt khúc cua (GetCornerSeverity) và hướng tiếp tuyến (GetTrackTangent) từ RacingLine để phanh, vượt và né biên tự nhiên.")
    add_bullet(doc, "Hệ thống vật phẩm & Tên lửa HomingKartMissile: ", "Ngoài hộp vật phẩm thông thường, tên lửa dẫn đường HomingKartMissile (kế thừa NetworkBehaviour) dùng hàm PredictTargetPosition để đón đầu hướng chạy của đối thủ và bám sát ở cự ly cuối (terminalGuidanceDistance).")
    add_bullet(doc, "Chơi mạng trực tuyến (PoseKartOnlineSession.cs): ", "Kết nối Unity.Services.Core, Authentication và Unity.Services.Multiplayer (ISession) cho phép Host tạo phòng tối đa maxPlayers = 8 người kèm mã JoinCode ngắn gọn; tiến trình vòng đua và checkpoint được đồng bộ chuẩn xác qua LapTracker.")


def build_chapter_3(doc, tracker):
    add_chapter(doc, tracker, "CHƯƠNG 3: GIAO DIỆN GAME, HIỆN THỰC VÀ KIỂM THỬ", page_break=True)

    add_sec_sub(doc, tracker, "3.1. Các màn hình chính và Phím tắt vận hành")
    add_p(
        doc,
        "Trò chơi được tổ chức thành 3 màn chơi (Scenes) theo cấu hình ProjectSettings/EditorBuildSettings.asset: bắt đầu từ màn hình chọn xe PoseKart_VehicleSelect.unity, chuyển qua sảnh chờ mạng PoseKart_OnlineLobby.unity (nếu chọn chơi Online) và tiến vào đường đua chính PoseKart_ReferenceIsland.unity.",
        first_line_indent_cm=0.6,
    )
    add_screenshot_placeholder(
        doc,
        tracker,
        "Giao diện chọn phương tiện và chế độ chơi (PoseKart_VehicleSelect.unity)",
        "Chụp màn hình lúc đang ở giao diện chọn xe đầu game (hiển thị mẫu xe, nút chọn chế độ điều khiển / chơi Online).",
    )
    add_screenshot_placeholder(
        doc,
        tracker,
        "Giao diện sảnh chờ trực tuyến tạo và nhập JoinCode (PoseKart_OnlineLobby.unity)",
        "Chụp màn hình Online Lobby khi đã tạo phòng có hiển thị mã JoinCode và danh sách người chơi.",
    )

    add_p(
        doc,
        "Khi vào đường đua, hệ thống nhúng trực tiếp khung xem trước webcam ở góc màn hình HUD qua cổng UDP 5053 giúp người chơi quan sát khớp tay ngay trong lúc lái mà không bị che khuất tầm nhìn đường đua. Người chơi cũng có thể tinh chỉnh nhanh bằng 6 phím tắt tích hợp:",
        first_line_indent_cm=0.6,
    )
    add_numbered_table(
        doc,
        tracker,
        "Bảng phím tắt thao tác nhanh trong khi đua bằng Hand Tracking",
        ["Phím tắt", "Thành phần xử lý", "Tác dụng"],
        [
            ("F1", "PoseKartHandCameraPreview.cs", "Ẩn hoặc hiện khung camera xem trước ở góc màn hình."),
            ("F3", "UDP 5054 -> hand_control.py", "Hiệu chỉnh lại góc 0° (Calibrate) theo tư thế tay hiện tại."),
            ("F4", "PoseKartHandInputProvider.cs", "Bật hoặc tắt chế độ hỗ trợ bám đường thông minh (Smart Steering)."),
            ("F5", "UDP 5054 -> hand_control.py", "Đảo chiều đánh lái trái/phải (Invert steering)."),
            ("F6", "UDP 5054 -> hand_control.py", "Chuyển đổi qua lại giữa chế độ lái 2 tay và 1 tay (Comfort Mode)."),
            ("F7", "UDP 5054 -> hand_control.py", "Khôi phục toàn bộ hiệu chỉnh về mặc định ban đầu (Reset)."),
        ],
        col_widths_inches=[0.9, 2.2, 3.3],
        align_cols=[WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT],
    )

    add_screenshot_placeholder(
        doc,
        tracker,
        "Đang điều khiển xe bằng 2 tay kèm khung Webcam nhúng ở góc màn hình HUD",
        "Chụp cảnh đang lái xe trên đường đua PoseKart_ReferenceIsland có khung camera góc màn hình đang vẽ khung xương 2 tay.",
    )
    add_screenshot_placeholder(
        doc,
        tracker,
        "Chế độ lái 1 tay (Comfort Mode) kèm bảng thông số HUD tốc độ và Nitro",
        "Chụp cảnh nhấn F6 chuyển sang lái 1 tay (khung camera góc hiện 1 tay kèm vạch căn giữa) trên đường đua.",
    )

    add_sec_sub(doc, tracker, "3.2. Trải nghiệm Gameplay: Auto-Drift, Vật phẩm và Kết thúc trận")
    add_p(
        doc,
        "Khi bước vào các khúc cua tốc độ cao, tính năng Auto-Drift tự động kích hoạt hiệu ứng trượt bánh, nghiêng khung xe và phát tia lửa theo từng cấp độ, giúp quá trình tích lũy và xả Nitro diễn ra liền mạch. Các xe AI cùng tham gia tranh chấp thứ hạng, tránh tường biên và chịu tác động từ tên lửa dẫn đường HomingKartMissile cho tới khi hệ thống chốt bảng xếp hạng cuối chặng.",
        first_line_indent_cm=0.6,
    )
    add_screenshot_placeholder(
        doc,
        tracker,
        "Hiệu ứng Auto-Drift vào cua phát tia lửa và kích hoạt Nitro tăng tốc",
        "Chụp khoảnh khắc xe đang nghiêng thân drift có tia lửa ở bánh sau hoặc đang xả lửa Nitro.",
    )
    add_screenshot_placeholder(
        doc,
        tracker,
        "Tranh tài cùng các xe AI và sử dụng vật phẩm trên đường đua",
        "Chụp cảnh có nhiều xe AI chạy cùng trên đường đua hoặc khoảnh khắc dùng vật phẩm (bắn tên lửa / ăn hộp vật phẩm).",
    )
    add_screenshot_placeholder(
        doc,
        tracker,
        "Màn hình hoàn thành chặng đua và bảng xếp hạng chung cuộc (Finish UI)",
        "Chụp màn hình lúc cán đích hiện chữ FINISH hoặc bảng kết quả xếp hạng, thời gian hoàn thành.",
    )

    add_sec_sub(doc, tracker, "3.3. Tổ chức mã nguồn và Tham số cấu hình thực tế")
    add_p(
        doc,
        "Mã nguồn dự án tách làm hai phần rõ ràng: thư mục HandTracking/ phụ trách Thị giác máy tính bằng Python và thư mục Assets/PoseKart/Scripts 1/ phụ trách toàn bộ logic game bằng C#.",
        first_line_indent_cm=0.6,
    )
    add_code_block(
        doc,
        "Cấu hình mặc định đã tinh chỉnh trong HandTracking/calibration.json",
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

    add_sec_sub(doc, tracker, "3.4. Kết quả kiểm thử vận hành các tính năng chính")
    add_numbered_table(
        doc,
        tracker,
        "Bảng kết quả kiểm thử chức năng hệ thống PoseKart",
        ["STT", "Hạng mục kiểm thử", "Cách thức kiểm tra", "Kết quả ghi nhận"],
        [
            ("1", "Tự động bật/tắt tiến trình CV", "Vào màn chơi có Hand Tracking và thoát game.", "Tự chạy ẩn bằng ProcessLauncher và gửi QUIT qua UDP 5054 để đóng sạch tiến trình khi thoát."),
            ("2", "Hiển thị Camera góc & Phím tắt", "Quan sát khung góc màn hình và bấm thử F1, F3, F5, F6, F7.", "Ảnh JPEG 320x240 qua UDP 5053 mượt; các phím tắt phản hồi tức thì qua UDP 5054."),
            ("3", "Smart Steering & Tốc độ tay", "Đánh lái mạnh về mép đường khi bật/tắt F4.", "Khi bật F4, xe được trợ lực bám hành lang ±3.4m và chạy tốc độ 0.8x êm hơn rõ rệt."),
            ("4", "Auto-Drift & Nitro 4 cấp", "Vào cua ở tốc độ >= 56 km/h và xòe 1 trong 2 tay (OPEN_PALM 1 bên).", "Xe tự vào drift nghiêng thân phát tia lửa; Nitro kích hoạt đúng tầng Single/Double/Perfect/Shockwave."),
            ("5", "Đua AI & Chơi mạng JoinCode", "Đua đủ vòng với AI và ghép 2 máy vào phòng Online Lobby.", "AI chạy theo RacingLine 11 trạng thái; phòng Online JoinCode tối đa 8 người đồng bộ LapTracker ổn định."),
        ],
        col_widths_inches=[0.5, 1.6, 1.9, 2.4],
        align_cols=[WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT],
    )


def build_chapter_4_5_and_refs(doc, tracker):
    add_chapter(doc, tracker, "CHƯƠNG 4: KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN", page_break=True)

    add_sec_sub(doc, tracker, "4.1. Kết quả đạt được")
    add_bullet(doc, "Kết nối thành công AI Thị giác máy tính vào Game 3D thời gian thực: ", "Xây dựng hoàn chỉnh luồng điều khiển xe bằng cử chỉ tay (2 tay và 1 tay) thông qua MediaPipe HandLandmarker và giao tiếp 3 kênh UDP 5052/5053/5054 chạy ổn định.")
    add_bullet(doc, "Cải thiện rõ rệt khả năng kiểm soát xe bằng tay: ", "Kết hợp Smart Steering trên RacingLine, cân bằng tốc độ 0.8x và cơ chế Auto-Drift giúp người chơi mới dễ dàng làm chủ khúc cua mà không cần giữ cử chỉ phức tạp.")
    add_bullet(doc, "Hoàn thiện chế độ chơi đơn và trực tuyến: ", "Đầy đủ hệ thống vòng đua (LapTracker), đối thủ AI, vũ khí HomingKartMissile và chơi mạng qua JoinCode.")

    add_sec_sub(doc, tracker, "4.2. Hạn chế còn tồn tại")
    add_bullet(doc, "Nhạy cảm với ánh sáng nền: ", "Khi quay ngược sáng hoặc thiếu sáng, MediaPipe có thể nhận diện bàn tay thiếu ổn định.")
    add_bullet(doc, "Chưa hỗ trợ Hand Tracking trên bản Web: ", "Do sử dụng tiến trình phụ Python/EXE và UDP Socket nội bộ trên Windows nên phiên bản WebGL hiện chỉ hỗ trợ điều khiển bàn phím.")
    add_bullet(doc, "Trạng thái xe sau khi cán đích: ", "Khi vừa kết thúc chặng đua (RaceState.Finished), việc khóa quyền lái/ga tức thời giữa đường đôi khi khiến xe đứng dừng hơi khựng nhẹ hoặc bị xe AI chạy sau va chạm nhẹ.")

    add_sec_sub(doc, tracker, "4.3. Hướng phát triển")
    add_bullet(doc, "Chuyển sang MediaPipe Web cho nền tảng trình duyệt: ", "Nghiên cứu cầu nối MediaPipe JavaScript sang Unity WebGL để phát hành game chơi trực tiếp bằng webcam trên nền tảng như itch.io.")
    add_bullet(doc, "Bổ sung Auto-Pilot sau vạch đích & Đa dạng đường đua: ", "Cho xe tự chạy chậm vào lề mượt mà sau khi cán đích và thiết kế thêm các bản đồ mới có địa hình, thời tiết khác nhau.")

    add_chapter(doc, tracker, "CHƯƠNG 5: PHÂN CÔNG CÔNG VIỆC VÀ TIẾN ĐỘ THỰC HIỆN", page_break=True)
    add_callout(
        doc,
        "Lưu ý cập nhật",
        "Điền đầy đủ MSSV, Họ tên các thành viên Nhóm 2 và phần trăm đóng góp thực tế khớp với Trang bìa trước khi xuất file PDF nộp giảng viên Nguyễn Ngọc Lễ.",
        fill_hex="EFF6FF",
        border_hex="15438A",
    )
    add_numbered_table(
        doc,
        tracker,
        "Bảng phân công công việc giữa các thành viên Nhóm 2",
        ["STT", "MSSV", "Họ và tên", "Phần việc phụ trách chính", "Đóng góp (%)"],
        [
            ("1", "[MSSV 1]", "[Họ và tên SV 1]", "Phân hệ Hand Tracking Python (hand_control.py, virtual_steering.py, gesture_detector.py, calibration.json), giao thức UDP 5052/5053/5054, Camera góc màn hình & Launcher.", "[...%]"),
            ("2", "[MSSV 2]", "[Họ và tên SV 2]", "Động lực học xe CarController (Auto-Drift, 4 tầng Nitro), Smart Steering trên RacingLine, hiệu ứng KartVisualJuice, AI đối thủ (AIRacerBrain) và tên lửa dẫn đường.", "[...%]"),
            ("3", "[MSSV 3]", "[Họ và tên SV 3]", "Tích hợp chơi mạng Online Lobby (UGS Multiplayer, JoinCode), đồng bộ checkpoint LapTracker, thiết kế giao diện HUD & các Scene, kiểm thử tổng thể.", "[...%]"),
            ("4", "[MSSV 4]", "[Họ và tên SV 4]", "Hỗ trợ hoàn thiện Scene, quay video demo YouTube, đóng gói Packages, biên soạn slide thuyết trình và rà soát báo cáo.", "[...%]"),
        ],
        col_widths_inches=[0.5, 1.0, 1.4, 2.7, 0.8],
        align_cols=[WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.CENTER],
    )

    add_numbered_table(
        doc,
        tracker,
        "Tiến độ thực hiện đồ án theo từng giai đoạn",
        ["Giai đoạn", "Nội dung thực hiện", "Kết quả đạt được"],
        [
            ("Giai đoạn 1", "Khảo sát công nghệ MediaPipe, thiết lập Unity project (URP) và đường đua mẫu.", "Chạy thử nghiệm được xe cơ bản và webcam."),
            ("Giai đoạn 2", "Hoàn thiện kênh truyền UDP 5052 và giải thuật vô lăng ảo 2 tay.", "Điều khiển được xe trong Unity bằng cử chỉ tay."),
            ("Giai đoạn 3", "Phát triển AI đối thủ (11 trạng thái), hệ thống vật phẩm, Nitro và hiệu ứng.", "Hoàn chỉnh vòng lặp đua xe Offline."),
            ("Giai đoạn 4", "Tích hợp Online Lobby (JoinCode), Camera preview góc (UDP 5053/5054), Smart Steering và Auto-Drift.", "Nâng cấp trải nghiệm lái mượt và chơi mạng 8 người."),
            ("Giai đoạn 5", "Kiểm thử toàn diện, quay video demo, đóng gói Packages và hoàn thiện báo cáo/slide.", "Đầy đủ hồ sơ nộp môn học."),
        ],
        col_widths_inches=[1.1, 3.2, 2.1],
    )

    add_chapter(doc, tracker, "TÀI LIỆU THAM KHẢO", page_break=True)
    add_sec_leaf(doc, "Tiếng Việt")
    add_p(doc, "1. Khoa Công nghệ Thông tin – Trường ĐH Công nghiệp TP.HCM (2025), Tài liệu hướng dẫn thực hiện và trình bày báo cáo đồ án môn học, TP. Hồ Chí Minh.", size=11.5, align=WD_ALIGN_PARAGRAPH.LEFT, space_after=6)
    add_sec_leaf(doc, "Tiếng Anh")
    eng_refs = [
        "2. Google AI for Developers (2025), Hand landmarks detection guide (MediaPipe Tasks Vision), https://ai.google.dev/edge/mediapipe/solutions/vision/hand_landmarker",
        "3. I. Millington and J. Funge (2019), Artificial Intelligence for Games, 3rd ed., CRC Press / Morgan Kaufmann, Boca Raton, FL, USA.",
        "4. OpenCV Team (2025), OpenCV Documentation – VideoCapture & Image Encoding, https://docs.opencv.org",
        "5. Unity Technologies (2025), Unity Manual – Physics, Universal Render Pipeline (URP), Netcode for GameObjects & Unity Gaming Services Multiplayer, https://docs.unity3d.com",
    ]
    for ref in eng_refs:
        add_p(doc, ref, size=11.5, align=WD_ALIGN_PARAGRAPH.LEFT, space_after=6)

    add_chapter(doc, tracker, "PHỤ LỤC", page_break=True)
    add_sec_leaf(doc, "A. Danh sách Scene cấu hình Build (ProjectSettings/EditorBuildSettings.asset)")
    add_bullet(doc, "Scene 0: ", "PoseKart_VehicleSelect.unity — Màn hình chọn phương tiện và chế độ chơi.")
    add_bullet(doc, "Scene 1: ", "PoseKart_ReferenceIsland.unity — Đường đua 3D chính kèm AI, Smart Steering và Camera góc.")
    add_bullet(doc, "Scene 2: ", "PoseKart_OnlineLobby.unity — Sảnh chờ tạo/nhập JoinCode tối đa 8 người chơi.")
    add_sec_leaf(doc, "B. Lưu ý đóng gói Packages và Chạy thử nghiệm")
    add_bullet(doc, "Đóng gói Packages nộp môn học: ", "Có thể xuất tệp .unitypackage chỉ chứa thư mục Assets/PoseKart hoặc nén thư mục dự án sau khi xóa bỏ các thư mục cache của Unity (Library/, Temp/, Logs/, obj/) để dung lượng gọn nhẹ nhất.")
    add_bullet(doc, "Yêu cầu khi chạy trực tiếp từ Unity Editor: ", "Đảm bảo máy có webcam hoạt động tốt và môi trường Python đã cài đặt thư viện mediapipe, opencv-python, numpy (hoặc sử dụng bản đóng gói sẵn hand_control.exe trong StreamingAssets/HandTracking/).")


def generate_document(toc_data=None, fig_data=None, tbl_data=None):
    tracker = ReportTracker()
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
    normal_style.font.size = Pt(12.5)

    build_cover_page(doc)
    setup_headers_footers(section)

    # MỤC LỤC
    doc.add_page_break()
    p_toc_h = doc.add_paragraph()
    p_toc_h.paragraph_format.space_after = Pt(8)
    set_run_font(p_toc_h.add_run("MỤC LỤC"), FONT_BODY, 15.5, bold=True, color=COLOR_IUH_BLUE)
    add_paragraph_bottom_border(p_toc_h, color="15438A", sz="10")
    add_callout(
        doc,
        "Mẹo cập nhật số trang nhanh",
        "Sau khi chèn hết 7 ảnh chụp màn hình game và điền tên thành viên, bạn chỉ cần đặt con trỏ tại trang Mục lục này và dùng References -> Update Table trong Word (hoặc điền tay số trang tương ứng).",
        fill_hex="FFFBEB",
        border_hex="D97706",
    )
    for title, level in (toc_data or []):
        p = doc.add_paragraph()
        p.paragraph_format.space_before = Pt(3 if level == 1 else 1)
        p.paragraph_format.space_after = Pt(2)
        p.paragraph_format.line_spacing = 1.2
        indent = "" if level == 1 else "    "
        r = p.add_run(indent + title)
        set_run_font(
            r,
            FONT_BODY,
            12 if level == 1 else 11.5,
            bold=(level == 1),
            color=COLOR_DARK_BLUE if level == 1 else COLOR_TEXT_DARK,
        )

    # DANH MỤC HÌNH ẢNH & BẢNG BIỂU (gộp chung 1 trang gọn cho tổng bài tầm ~20 trang)
    doc.add_page_break()
    p_fig_h = doc.add_paragraph()
    p_fig_h.paragraph_format.space_after = Pt(6)
    set_run_font(p_fig_h.add_run("DANH MỤC CÁC HÌNH ẢNH"), FONT_BODY, 15, bold=True, color=COLOR_IUH_BLUE)
    add_paragraph_bottom_border(p_fig_h, color="15438A", sz="10")
    for fl in (fig_data or []):
        add_p(doc, fl, size=11.5, align=WD_ALIGN_PARAGRAPH.LEFT, space_after=3, line_spacing=1.2)

    p_tbl_h = doc.add_paragraph()
    p_tbl_h.paragraph_format.space_before = Pt(14)
    p_tbl_h.paragraph_format.space_after = Pt(6)
    set_run_font(p_tbl_h.add_run("DANH MỤC CÁC BẢNG BIỂU"), FONT_BODY, 15, bold=True, color=COLOR_IUH_BLUE)
    add_paragraph_bottom_border(p_tbl_h, color="15438A", sz="10")
    for tl in (tbl_data or []):
        add_p(doc, tl, size=11.5, align=WD_ALIGN_PARAGRAPH.LEFT, space_after=3, line_spacing=1.2)

    build_chapter_1(doc, tracker)
    build_chapter_2(doc, tracker)
    build_chapter_3(doc, tracker)
    build_chapter_4_5_and_refs(doc, tracker)

    return doc, tracker


def main():
    _, first_tracker = generate_document()
    final_doc, final_tracker = generate_document(
        toc_data=first_tracker.toc_items,
        fig_data=first_tracker.figures,
        tbl_data=first_tracker.tables,
    )
    output_path = "BAO_CAO_DO_AN_POSEKART.docx"
    final_doc.save(output_path)
    print(
        f"Successfully generated: {os.path.abspath(output_path)} | "
        f"TOC={len(final_tracker.toc_items)} | Screenshots={len(final_tracker.figures)} | Tables={len(final_tracker.tables)}"
    )


if __name__ == "__main__":
    main()
