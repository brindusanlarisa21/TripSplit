using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId}/expenses")]
[Authorize]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public ExpensesController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetExpenses(int tripId)
    {
        try
        {
            var expenses = await _expenseService.GetExpensesAsync(tripId, GetUserId());
            return Ok(expenses);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("balances")]
    public async Task<IActionResult> GetBalances(int tripId)
    {
        try
        {
            var balances = await _expenseService.GetBalancesAsync(tripId, GetUserId());
            return Ok(balances);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateExpense(int tripId, CreateExpenseDto dto)
    {
        try
        {
            var expense = await _expenseService.CreateExpenseAsync(tripId, dto, GetUserId());
            return CreatedAtAction(nameof(GetExpenses), new { tripId }, expense);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{expenseId}")]
    public async Task<IActionResult> DeleteExpense(int tripId, int expenseId)
    {
        try
        {
            await _expenseService.DeleteExpenseAsync(tripId, expenseId, GetUserId());
            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{expenseId}")]
    public async Task<IActionResult> UpdateExpense(int tripId, int expenseId, UpdateExpenseDto dto)
    {
        try
        {
            var expense = await _expenseService.UpdateExpenseAsync(tripId, expenseId, dto, GetUserId());
            return Ok(expense);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("settle")]
    public async Task<IActionResult> SettleDebt(int tripId, SettleDebtDto dto)
    {
        try
        {
            await _expenseService.SettleDebtAsync(tripId, dto, GetUserId());
            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
