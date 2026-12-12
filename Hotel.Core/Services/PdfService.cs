using Hotel.Core.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hotel.Core.Services;

public static class PdfService
{
    static PdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] GenerateReservationVoucher(Reservation r)
    {
        var clientName = r.Client?.FullName ?? "";
        var clientEmail = r.Client?.Email ?? "";
        var roomNumber = r.Room?.Number ?? "";
        var roomTypeName = r.Room?.RoomType?.Name ?? "";
        var nights = Math.Max(1, (r.CheckOut.Date - r.CheckIn.Date).Days);
        var amountPaid = r.Payments?.Sum(p => p.Amount) ?? 0;

        var qrContent = $"RES-{r.Id}|{clientName}|{roomNumber}|{r.CheckIn:yyyy-MM-dd}|{r.CheckOut:yyyy-MM-dd}";
        var qrBytes = QrService.GeneratePng(qrContent);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingBottom(12).Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Atlas Hotel").FontSize(22).Bold().FontColor(Colors.Blue.Darken3);
                        col.Item().Text("Booking Voucher").FontSize(12).FontColor(Colors.Grey.Darken1);
                    });

                    row.ConstantItem(180).AlignRight().Column(col =>
                    {
                        col.Item().Text($"Reservation #RES-{r.Id}").FontSize(13).Bold();
                        col.Item().Text($"Status: {r.Status}").FontSize(11)
                            .FontColor(r.Status == "Cancelled" ? Colors.Red.Darken2 : Colors.Green.Darken2);
                    });
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Spacing(16);

                    col.Item().Background(Colors.Grey.Lighten4).Padding(12).Column(clientCol =>
                    {
                        clientCol.Spacing(4);
                        clientCol.Item().Text("Guest Information").FontSize(13).Bold();
                        clientCol.Item().Text($"Name: {clientName}");
                        clientCol.Item().Text($"Email: {clientEmail}");
                    });

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(180);
                            columns.RelativeColumn();
                        });

                        void AddRow(string label, string value)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8)
                                .Text(label).SemiBold().FontColor(Colors.Grey.Darken2);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8)
                                .Text(value);
                        }

                        AddRow("Room", string.IsNullOrEmpty(roomTypeName) ? roomNumber : $"{roomNumber} ({roomTypeName})");
                        AddRow("Check-in", r.CheckIn.ToString("yyyy-MM-dd"));
                        AddRow("Check-out", r.CheckOut.ToString("yyyy-MM-dd"));
                        AddRow("Nights", nights.ToString());
                        AddRow("Total price", $"{r.TotalPrice:F2}");
                        AddRow("Amount paid", $"{amountPaid:F2}");
                        AddRow("Status", r.Status);
                    });

                    col.Item().PaddingTop(10).Row(qrRow =>
                    {
                        qrRow.ConstantItem(120).Image(qrBytes);
                        qrRow.RelativeItem().PaddingLeft(16).AlignMiddle().Column(noteCol =>
                        {
                            noteCol.Spacing(4);
                            noteCol.Item().Text("Check-in Verification").Bold();
                            noteCol.Item().Text("Present this voucher at the reception desk upon arrival.")
                                .FontColor(Colors.Grey.Darken1);
                            noteCol.Item().Text(qrContent).FontSize(9).FontColor(Colors.Grey.Darken2);
                        });
                    });
                });

                page.Footer().AlignCenter().Text($"Generated on {DateTime.Now:yyyy-MM-dd HH:mm} — Atlas Hotel")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
            });
        }).GeneratePdf();
    }
}
