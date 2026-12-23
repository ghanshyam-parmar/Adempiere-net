namespace Adempiere.Exceptions;

/// <summary>Thrown when mandatory fields are empty.</summary>
public class FillMandatoryException : AdempiereException
{
    /// <summary>Creates the exception for the given fields.</summary>
    public FillMandatoryException(params string[] fields)
        : base("@FillMandatory@ " + BuildMessage(fields))
    {
    }

    private static string BuildMessage(string[] fields)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var f in fields)
        {
            if (sb.Length > 0)
            {
                sb.Append(", ");
            }

            sb.Append('@').Append(f).Append('@');
        }

        return sb.ToString();
    }
}