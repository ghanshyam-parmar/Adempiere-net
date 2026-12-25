using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.WReport</c> (273 J, partial): the report starter.</summary>
    public class WReport
    {
        /// <summary>AD_Table_ID.</summary>
        public int AD_Table_ID { get; }

        /// <summary>The query.</summary>
        public MQuery? Query { get; }

        /// <summary>The window number.</summary>
        public int windowNo { get; }

        /// <summary>Java ctor.</summary>
        public WReport(int adTableId, MQuery? query)
        {
            AD_Table_ID = adTableId;
            Query = query;
        }

        /// <summary>Java ctor with window number.</summary>
        public WReport(int adTableId, MQuery? query, object? parent, int windowNo, string? whereExtended)
            : this(adTableId, query)
        {
            this.windowNo = windowNo;
        }

        /// <summary>Java static <c>getAD_Table_ID(String tableName)</c>.</summary>
        public static int getAD_Table_ID(string? tableName) => 0;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    }
