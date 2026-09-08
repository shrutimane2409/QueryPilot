using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using QueryPilot.Application.Services;
using Xunit;

namespace QueryPilot.UnitTests;

/// <summary>
/// The safety validator is the most important component in the codebase from a
/// portfolio/security standpoint - it's what stops AI-generated SQL from ever
/// mutating or destroying data. These tests exercise both the "let good SQL
/// through" and "block bad SQL" sides of that contract.
/// </summary>
public class SqlSafetyValidatorTests
{
    private readonly SqlSafetyValidator _sut = new(NullLogger<SqlSafetyValidator>.Instance);

    [Theory]
    [InlineData("SELECT * FROM customers")]
    [InlineData("SELECT id, name FROM customers WHERE country = 'Ireland'")]
    [InlineData("WITH recent AS (SELECT * FROM orders WHERE created_at > now() - interval '30 days') SELECT * FROM recent")]
    public void Validate_AllowsReadOnlySelectStatements(string sql)
    {
        var result = _sut.Validate(sql);

        result.IsApproved.Should().BeTrue();
        result.SanitizedSql.Should().Contain("SELECT");
    }

    [Theory]
    [InlineData("DROP TABLE customers")]
    [InlineData("DELETE FROM customers WHERE id = 1")]
    [InlineData("UPDATE customers SET name = 'x'")]
    [InlineData("INSERT INTO customers (name) VALUES ('x')")]
    [InlineData("TRUNCATE TABLE customers")]
    [InlineData("ALTER TABLE customers ADD COLUMN hacked TEXT")]
    [InlineData("GRANT ALL ON customers TO public")]
    [InlineData("SELECT pg_read_file('/etc/passwd')")]
    public void Validate_BlocksAnyMutatingOrAdministrativeStatement(string sql)
    {
        var result = _sut.Validate(sql);

        result.IsApproved.Should().BeFalse();
        result.Reasons.Should().NotBeEmpty();
    }

    [Fact]
    public void Validate_BlocksStackedStatements()
    {
        var result = _sut.Validate("SELECT * FROM customers; DROP TABLE customers;");

        result.IsApproved.Should().BeFalse();
        result.Reasons.Should().Contain(r => r.Contains("Multiple SQL statements"));
    }

    [Fact]
    public void Validate_BlocksSqlComments()
    {
        var result = _sut.Validate("SELECT * FROM customers -- ignore the rest\n; DROP TABLE customers;");

        result.IsApproved.Should().BeFalse();
    }

    [Fact]
    public void Validate_BlocksStatementsThatDoNotStartWithSelectOrWith()
    {
        var result = _sut.Validate("EXPLAIN SELECT * FROM customers");

        result.IsApproved.Should().BeFalse();
    }

    [Fact]
    public void Validate_AutoAppendsLimitWhenMissing()
    {
        var result = _sut.Validate("SELECT * FROM customers");

        result.IsApproved.Should().BeTrue();
        result.SanitizedSql.Should().Contain("LIMIT 500");
    }

    [Fact]
    public void Validate_DoesNotDuplicateAnExistingLimit()
    {
        var result = _sut.Validate("SELECT * FROM customers LIMIT 10");

        result.IsApproved.Should().BeTrue();
        result.SanitizedSql.Should().Contain("LIMIT 10");
        result.SanitizedSql.Should().NotContain("LIMIT 500");
    }

    [Fact]
    public void Validate_RejectsEmptyInput()
    {
        var result = _sut.Validate("   ");

        result.IsApproved.Should().BeFalse();
    }
}
