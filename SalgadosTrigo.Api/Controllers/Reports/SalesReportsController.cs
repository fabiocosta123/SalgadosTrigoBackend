using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Reports;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Controllers.Reports
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Finance)]
    [Route("api/reports")]
    public class SalesReportsController(SalesReportService reports) : ControllerBase
    {
        [HttpGet("top-customers")]
        public async Task<ActionResult<IReadOnlyList<TopCustomerResponse>>> TopCustomers()
        {
            return Ok(await reports.TopCustomers());
        }

        [HttpGet("top-products")]
        public async Task<ActionResult<IReadOnlyList<TopProductResponse>>> TopProducts()
        {
            return Ok(await reports.TopProducts());
        }

        [HttpGet("top-spenders")]
        public async Task<ActionResult<IReadOnlyList<TopSpenderResponse>>> TopSpenders()
        {
            return Ok(await reports.TopSpenders());
        }

        [HttpGet("seller-sales")]
        public async Task<ActionResult<IReadOnlyList<SellerSalesResponse>>> SellerSales(DateOnly from, DateOnly to)
        {
            if (from == default || to == default || to < from)
            {
                return Problem(
                    title: "Não foi possível consultar a venda por vendedor",
                    detail: "Informe o período.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await reports.SellerSales(from, to));
        }

        [HttpGet("margin")]
        public async Task<ActionResult<MarginReportResponse>> Margin(DateOnly from, DateOnly to)
        {
            if (from == default || to == default || to < from)
            {
                return Problem(
                    title: "Não foi possível consultar a margem",
                    detail: "Informe o período.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await reports.Margin(from, to));
        }

        [HttpGet("sales-summary")]
        public async Task<ActionResult<SalesSummaryResponse>> SalesSummary(DateOnly from, DateOnly to)
        {
            if (from == default || to == default || to < from)
            {
                return Problem(
                    title: "Não foi possível consultar o faturamento",
                    detail: "Informe o período.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await reports.SalesSummary(from, to));
        }

        [HttpGet("sales-summary/export")]
        public async Task<IActionResult> ExportSalesSummary(DateOnly from, DateOnly to)
        {
            if (from == default || to == default || to < from)
            {
                return Problem(
                    title: "Não foi possível exportar o faturamento",
                    detail: "Informe o período.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var csv = await reports.ExportSalesSummary(from, to);
            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "sales-summary.csv");
        }

        [HttpGet("idle-customers")]
        public async Task<ActionResult<IReadOnlyList<IdleCustomerResponse>>> IdleCustomers(int days)
        {
            if (days <= 0)
            {
                return Problem(
                    title: "Não foi possível consultar os clientes parados",
                    detail: "Informe o período em dias.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await reports.IdleCustomers(days));
        }
    }
}