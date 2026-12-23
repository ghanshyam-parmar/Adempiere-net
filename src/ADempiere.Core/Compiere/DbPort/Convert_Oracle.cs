namespace Compiere.DbPort;

/// <summary>
/// Oracle dialect pass-through converter.
/// Port of <c>org.compiere.dbPort.Convert_Oracle</c>.
/// </summary>
public class Convert_Oracle : Convert
{
    /// <inheritdoc />
    protected override List<string> ConvertStatement(string sqlStatement) => [sqlStatement];

    /// <inheritdoc />
    public override bool IsOracle() => true;
}
