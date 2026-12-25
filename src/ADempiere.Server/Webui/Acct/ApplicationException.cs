using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.exception;

    /// <summary>Port of <c>org.adempiere.webui.exception.ApplicationException</c> (42 J).</summary>
    public class ApplicationException : System.Exception
    {
        /// <summary>Java ctor.</summary>
        public ApplicationException(string? msg) : base(msg)
        {
        }

        /// <summary>Java ctor (msg, ex).</summary>
        public ApplicationException(string? msg, System.Exception? ex) : base(msg, ex)
        {
        }
    }
