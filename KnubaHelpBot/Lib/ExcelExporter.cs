using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace KnubaHelpBot.Lib;

public static class ExcelExporter
{
    public static async Task<MemoryStream> ExportToExcelAsync()
    {
        await using var db = new BotDbContext();

        var forms = await db.HelpForms
            .Include(f => f.Files)
            .Where(f => !f.IsActive)
            .AsNoTracking()
            .ToListAsync();

        var stream = new MemoryStream();
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("HelpForms");
        
        ws.Cell("A1").Value = "TelegramTag";
        ws.Cell("B1").Value = "FullName";
        ws.Cell("C1").Value = "Group";
        ws.Cell("D1").Value = "Wishes";

        int row = 2;

        foreach (var form in forms)
        {
            ws.Cell(row, 1).Value = form.TelegramTag;
            ws.Cell(row, 2).Value = form.FullName;
            ws.Cell(row, 3).Value = form.Group;
            ws.Cell(row, 4).Value = form.Wishes;

            int col = 5;

            foreach (var file in form.Files)
            {
                if (file.FileType is "photo" or "jpg" or "png")
                {
                    using var ms = new MemoryStream(file.FileData);
                    ws.AddPicture(ms)
                        .MoveTo(ws.Cell(row, col))
                        .WithSize(100, 100);
                    ws.Column(col).Width = 15;
                }

                col++;
            }

            ws.Row(row).Height = 80;

            row++;
        }

        ws.Columns(1, 4).AdjustToContents();

        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}
