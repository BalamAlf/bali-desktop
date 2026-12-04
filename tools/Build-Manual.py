"""Render the Spanish release manual from its GitHub Markdown and WPF captures."""
import re
import sys
from html import escape
from pathlib import Path

from PIL import Image
from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.utils import ImageReader
from reportlab.platypus import Paragraph

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "docs" / "MANUAL_1.17.1_ES.md"


def slug(heading):
    return re.sub(r"[^\w -]", "", heading.lower()).replace(" ", "-")


def make_manual(target):
    from reportlab.pdfgen import canvas

    pages = SOURCE.read_text(encoding="utf-8-sig").strip().split("<!-- pagina -->")
    document = canvas.Canvas(str(target), pagesize=A4)
    document.setTitle("Bali Desktop · Manual de usuario 1.17.1 RC1")
    document.setAuthor("Bali Desktop")
    document.setSubject("Guía de instalación y uso en español")
    width, height = A4
    margin = 47
    usable = width - 2 * margin
    navy = colors.HexColor("#142737")
    teal = colors.HexColor("#006875")
    subtle = colors.HexColor("#4D5E69")
    line_color = colors.HexColor("#DCE7EC")
    body = ParagraphStyle("Body", fontName="Helvetica", fontSize=10.5, leading=15,
                          textColor=navy, alignment=TA_LEFT)
    cover = ParagraphStyle("Cover", parent=body, textColor=colors.HexColor("#DEF2F5"),
                           fontSize=13, leading=19)
    headings = {
        slug(page.strip().splitlines()[0].lstrip("# ")): index
        for index, page in enumerate(pages, start=1)
    }

    def rich(line):
        line = escape(line.replace('→', '›'))
        line = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", line)
        line = re.sub(r"`([^`]+)`", r'<font name="Courier" size="9">\1</font>', line)
        return re.sub(r"\[([^\]]+)\]\(([^)]+)\)",
                      lambda match: f'<a href="{match[2]}" color="#006875">{match[1]}</a>'
                      if match[2].startswith("https://") else match[1], line)

    for index, page in enumerate(pages, start=1):
        heading, *lines = page.strip().splitlines()
        heading = heading.lstrip("# ")
        document.bookmarkPage(slug(heading))
        document.addOutlineEntry(heading, slug(heading), level=0)
        dark = index == 1
        if dark:
            document.setFillColor(navy)
            document.rect(0, 0, width, height, fill=1, stroke=0)
        document.setFillColor(colors.HexColor("#8CDEE0") if dark else teal)
        document.setFont("Helvetica-Bold", 9)
        document.drawString(margin, height - 47, "BALI DESKTOP  /  GUÍA DE WINDOWS")
        document.setFillColor(colors.white if dark else navy)
        document.setFont("Helvetica-Bold", 40 if dark else (21 if len(heading) > 42 else 26))
        y = height - (179 if dark else 93)
        document.drawString(margin, y, heading)
        y -= 42 if dark else 31

        for line in lines:
            if not line.strip():
                y -= 8
                continue
            image = re.fullmatch(r"!\[(.+)\]\((.+)\)", line)
            toc = re.fullmatch(r"- \[(.+)\]\(#(.+)\)", line)
            if toc:
                entry, anchor = toc.groups()
                document.setFillColor(teal)
                document.setFont("Helvetica", 12)
                document.drawString(margin + 3, y, entry)
                document.drawRightString(width-margin-3, y, str(headings[anchor]))
                document.setStrokeColor(line_color)
                document.line(margin, y-9, width-margin, y-9)
                document.linkRect("", anchor, (margin, y-9, width-margin, y+15), relative=0, thickness=0)
                y -= 28
            elif image:
                caption, source = image.groups()
                with Image.open(SOURCE.parent / source) as artwork:
                    scale = min(usable / artwork.width, (350 if dark else 220) / artwork.height,
                                (y - 86) / artwork.height)
                    if scale <= 0:
                        raise ValueError(f"Insufficient space for image on page {index}")
                    new_width, new_height = artwork.width * scale, artwork.height * scale
                    document.drawImage(ImageReader(artwork), (width-new_width)/2, y-new_height,
                                       new_width, new_height, mask="auto")
                y -= new_height + 15
                document.setFont("Helvetica", 8.5)
                document.setFillColor(colors.HexColor("#DEF2F5") if dark else subtle)
                document.drawCentredString(width/2, y, caption)
                y -= 13
            else:
                text = rich(line)
                if line.startswith("- "):
                    text = "• " + text[2:]
                paragraph = Paragraph(text, cover if dark else body)
                _, block_height = paragraph.wrap(usable, y)
                paragraph.drawOn(document, margin, y - block_height)
                y -= block_height + 5

        if y < 70:
            raise ValueError(f"Page {index} overlaps its footer at y={y:.1f}")
        document.setStrokeColor(colors.HexColor("#395267") if dark else line_color)
        document.line(margin, 56, width-margin, 56)
        document.setFillColor(colors.HexColor("#DEF2F5") if dark else subtle)
        document.setFont("Helvetica", 9)
        document.drawString(margin, 39, "1.17.1 RC1  /  Manual de usuario en español")
        document.drawRightString(width-margin, 39, f"{index:02} / {len(pages):02}")
        if index > 2:
            document.linkRect("", "índice", (margin, 34, margin+245, 51), relative=0, thickness=0)
        document.showPage()
    document.save()


if __name__ == "__main__":
    make_manual(Path(sys.argv[1]))
