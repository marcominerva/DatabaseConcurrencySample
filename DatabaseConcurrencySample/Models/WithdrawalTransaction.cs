using System.ComponentModel.DataAnnotations;

namespace DatabaseConcurrencySample.Models;

public record class WithdrawalTransaction([Range(0.1D, double.MaxValue)] double Amount);
