using System;
using Microsoft.AspNetCore.Identity;

var alice = new IdentityUser("student-a");
var bob = new IdentityUser("student-b");
var hasher = new PasswordHasher<IdentityUser>();
var sample = Guid.NewGuid().ToString("N");
var first = hasher.HashPassword(alice, sample);
var second = hasher.HashPassword(bob, sample);
var again = hasher.HashPassword(alice, sample);
Console.WriteLine($"sameAccountEqual = {first == again}");
Console.WriteLine($"equal = {first == second}");
Console.WriteLine($"A = {hasher.VerifyHashedPassword(alice, first, sample)}");
Console.WriteLine($"B = {hasher.VerifyHashedPassword(bob, second, sample)}");
Console.WriteLine($"wrong = {hasher.VerifyHashedPassword(alice, first, sample + "x")}");

// The same input and stored record, verified under a stricter local policy.
var policy = new PasswordHasherOptions();
policy.IterationCount = checked(policy.IterationCount + 1);
var updated = new PasswordHasher<IdentityUser>(
    Microsoft.Extensions.Options.Options.Create(policy));
var result = updated.VerifyHashedPassword(alice, first, sample);
var wrong = updated.VerifyHashedPassword(alice, first, sample + "x");
Console.WriteLine($"updatedPolicy = {result}");
Console.WriteLine($"strictSuccessOnly = {result == PasswordVerificationResult.Success}");
Console.WriteLine($"updatedWrong = {wrong}");
if (result != PasswordVerificationResult.SuccessRehashNeeded ||
    wrong != PasswordVerificationResult.Failed)
    throw new InvalidOperationException("Unexpected policy comparison.");

var refreshed = updated.HashPassword(alice, sample);
var final = updated.VerifyHashedPassword(alice, refreshed, sample);
Console.WriteLine($"afterRefresh = {final}");
if (first == again || first == second ||
    hasher.VerifyHashedPassword(alice, first, sample) != PasswordVerificationResult.Success ||
    hasher.VerifyHashedPassword(bob, second, sample) != PasswordVerificationResult.Success ||
    hasher.VerifyHashedPassword(alice, first, sample + "x") != PasswordVerificationResult.Failed ||
    final != PasswordVerificationResult.Success)
    throw new InvalidOperationException("Unexpected verification result.");
Console.WriteLine("PASS");
