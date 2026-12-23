using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Pipo;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Model;

/// <summary>
/// Custom exporter class for handling the exporter of a custom package definition.
/// Port of <c>org.spin.model.MADPackageExpCustom</c> (183 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; Java package <c>org.spin.model</c> → C# namespace
/// <see cref="Adempiere.Spin.Model"/> (the namespace its eventual home <c>Adempiere\Spin\Model</c> uses), so it belongs
/// in <c>Adempiere\Spin\Model\MADPackageExpCustom.cs</c> after the lead relocates it.</para>
/// <para><b>Line-for-line port; no member omitted.</b> Documented substitutions:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/
/// <see cref="object"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/> (the generated
/// <see cref="X_AD_Package_Exp_Custom"/> base provides both constructors).</item>
/// <item><c>java.util.List</c> → <see cref="List{T}"/>; the <c>stream().forEach(...)</c> of <c>getAll</c> →
/// <c>foreach</c>; <c>entrySet().stream().map(...).collect(Collectors.toList())</c> →
/// <see cref="CCache{K,V}.Values"/> copied into a <see cref="List{T}"/>.</item>
/// <item><c>org.compiere.model.Query</c> → the ported <see cref="Query"/> (<c>setParameters</c> →
/// <see cref="Query.SetParameters"/>, <c>setOrderBy</c> → <see cref="Query.SetOrderBy"/>, <c>first</c>/<c>list</c> →
/// <see cref="Query.First{T}"/>/<see cref="Query.List{T}"/>); <c>CCache</c> → <see cref="CCache{K,V}"/> (<c>size</c> →
/// <see cref="CCache{K,V}.Size"/>, <c>get</c>/<c>put</c> → <see cref="CCache{K,V}.Get"/>/<see cref="CCache{K,V}.Put"/>).</item>
/// <item><c>get_ID()</c> → <see cref="PO.GetID"/>; the generated getters become properties: <c>getValue()</c> →
/// <see cref="X_AD_Package_Exp_Custom.Value"/>, <c>getClassname()</c> → <see cref="X_AD_Package_Exp_Custom.Classname"/>,
/// <c>getName()</c> → <see cref="X_AD_Package_Exp_Custom.Name"/>, <c>getAD_Package_Exp_Custom_ID()</c> →
/// <see cref="X_AD_Package_Exp_Custom.AD_Package_Exp_Custom_ID"/>.</item>
/// <item><c>org.adempiere.pipo.handler.GenericPOHandler</c> → <see cref="GenericPOHandler"/> (the port publishes it in
/// <c>Adempiere.Pipo</c>, folding Java's <c>handler</c> package segment into the namespace). <c>Class.forName(className)</c>
/// → <see cref="Type.GetType(string)"/> followed by an assembly lookup of <see cref="GenericPOHandler"/> (the port has no
/// context class loader; the same substitution as the ported <c>ProcessUtil</c> and
/// <see cref="Compiere.Model.MBankStatementLoader"/>); <c>getSuperclass()</c> → <see cref="Type.BaseType"/> walked up to
/// <see cref="GenericPOHandler"/>; <c>getDeclaredConstructor().newInstance()</c> →
/// <see cref="Activator.CreateInstance(Type)"/> cast to <see cref="GenericPOHandler"/> (Java's <c>ClassCastException</c>
/// cannot happen: the superclass walk already guarantees the type).</item>
/// <item><c>log</c> is Java's inherited <c>PO.log</c>; the ported <see cref="PO"/> exposes it only through
/// <see cref="PO.Get_Logger"/> (the <see cref="Compiere.Model.MBankStatementLoader"/> precedent), so
/// <c>log.fine/severe/finest</c> → <c>Get_Logger().Fine/Severe/Finest</c> and <c>log.log(Level.INFO, ...)</c> →
/// <c>Get_Logger().Log(LogLevel.Info, ...)</c>.</item>
/// <item>The class-not-found difference: <see cref="Type.GetType(string, bool)"/> returns <see langword="null"/> where
/// <c>Class.forName</c> throws <c>ClassNotFoundException</c>, so an unknown class name does not enter the
/// <c>catch</c> (no <c>log.severe</c>); it falls through to <c>log.finest("Not found: ...")</c>, which is exactly the
/// path Java takes after a caught <c>ClassNotFoundException</c>. The <c>catch</c> is kept for the reflection failures
/// .NET does throw (for example from the assembly lookup). Same trade-off as the ported <c>ProcessUtil</c>.</item>
/// <item><c>serialVersionUID</c> has no C# counterpart and is omitted; <c>throws Exception</c> on
/// <c>loadClass</c>/<c>getExporterInstance</c> is not declared (C# has no checked exceptions; the members can still
/// throw, exactly as Java).</item>
/// </list>
/// <para>The Java first constructor parameter is named <c>AD_AppSupport_ID</c> although the generated constructor treats
/// it as the <c>AD_Package_Exp_Custom_ID</c> record id; the port keeps that meaning and documents the Java naming
/// inconsistency instead of repeating the misleading name.</para>
/// </remarks>
public class MADPackageExpCustom : X_AD_Package_Exp_Custom
{
    /// <summary>Static cache keyed by <c>AD_Package_Exp_Custom_ID</c> (Java <c>exporterCacheIds</c>).</summary>
    private static readonly CCache<int, MADPackageExpCustom> exporterCacheIds = new(Table_Name, 30);

    /// <summary>Static cache keyed by <c>Value</c> (Java <c>exporterCacheValues</c>).</summary>
    private static readonly CCache<string, MADPackageExpCustom> exporterCacheValues = new(Table_Name, 30);

    /// <summary>
    /// Creates/loads a custom package exporter record.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adAppSupportId">Record id (Java names this parameter <c>AD_AppSupport_ID</c>; see the type
    /// remarks).</param>
    /// <param name="trxName">Transaction name.</param>
    public MADPackageExpCustom(IDictionary<string, object?> ctx, int adAppSupportId, string? trxName)
        : base(ctx, adAppSupportId, trxName)
    {
    }

    /// <summary>
    /// Creates a custom package exporter from the current reader row.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set (Java's <c>ResultSet</c>).</param>
    /// <param name="trxName">Transaction name.</param>
    public MADPackageExpCustom(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Get/Load a custom package exporter by id
    /// Get/Load Activity [CACHED].
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="definitionId">Custom package exporter id.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The exporter definition, or <see langword="null"/>.</returns>
    public static MADPackageExpCustom? GetById(IDictionary<string, object?> ctx, int definitionId, string? trxName)
    {
        if (definitionId <= 0)
        {
            return null;
        }

        var definition = exporterCacheIds.Get(definitionId);
        if (definition is not null && definition.GetID() > 0)
        {
            return definition;
        }

        definition = new Query(ctx, Table_Name, COLUMNNAME_AD_Package_Exp_Custom_ID + "=?", trxName)
            .SetParameters(definitionId)
            .First<MADPackageExpCustom>();
        if (definition is not null && definition.GetID() > 0)
        {
            var key = definition.Value;
            exporterCacheValues.Put(key!, definition);
            exporterCacheIds.Put(definition.GetID(), definition);
        }

        return definition;
    }

    /// <summary>
    /// Get All custom package exporters.
    /// </summary>
    /// <param name="ctx">Context (Java ignores it and uses <see cref="Env.GetCtx"/>).</param>
    /// <param name="resetCache">Whether to reload from the database.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The exporter definitions.</returns>
    public static List<MADPackageExpCustom> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        List<MADPackageExpCustom> definitionList;
        if (resetCache || exporterCacheIds.Size() > 0)
        {
            definitionList = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetOrderBy(COLUMNNAME_Value)
                .List<MADPackageExpCustom>();
            foreach (var definition in definitionList)
            {
                var key = definition.Value;
                exporterCacheIds.Put(definition.AD_Package_Exp_Custom_ID, definition);
                exporterCacheValues.Put(key!, definition);
            }

            return definitionList;
        }

        definitionList = new List<MADPackageExpCustom>(exporterCacheIds.Values());
        return definitionList;
    }

    /// <summary>Export class (Java <c>exporterHandler</c>).</summary>
    private GenericPOHandler? exporterHandler = null;

    /// <summary>
    /// Get the class from the custom package exporter.
    /// </summary>
    /// <returns>The handler class, or <see langword="null"/> when the configured class is not a
    /// <see cref="GenericPOHandler"/>.</returns>
    private Type? GetHandlerClass()
    {
        var className = Classname;
        //	Validate null values
        if (global::Compiere.Util.Util.IsEmpty(className))
        {
            return null;
        }

        try
        {
            var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className!)
                        ?? typeof(MADPackageExpCustom).Assembly.GetType(className!, false);
            //	Make sure that it is a PO class
            var superClazz = clazz?.BaseType;
            //	Validate super class
            while (superClazz is not null)
            {
                if (superClazz == typeof(GenericPOHandler))
                {
                    Get_Logger().Fine("Use: " + className);
                    return clazz;
                }

                //	Get Super Class
                superClazz = superClazz.BaseType;
            }
        }
        catch (Exception e)
        {
            Get_Logger().Severe(e.Message);
        }

        //	
        Get_Logger().Finest("Not found: " + className);
        return null;
    } //	GetHandlerClass

    /// <summary>
    /// Load the class for export.
    /// </summary>
    private void LoadClass()
    {
        if (exporterHandler is not null)
        {
            return;
        }

        //	Load it
        //	Get class from parent
        var clazz = GetHandlerClass();
        //	Not yet implemented
        if (clazz is null)
        {
            Get_Logger().Log(LogLevel.Info, "Using Standard Functional Setting");
            exporterHandler = null;
            return;
        }

        //	
        exporterHandler = (GenericPOHandler)Activator.CreateInstance(clazz)!;
    }

    /// <summary>
    /// Get the exporter instance.
    /// </summary>
    /// <returns>The exporter handler, or <see langword="null"/> when the standard functional setting is used.</returns>
    public GenericPOHandler? GetExporterInstance()
    {
        LoadClass();
        return exporterHandler;
    }

    /// <summary>
    /// Returns the record summary, exactly as the Java <c>toString()</c> does.
    /// </summary>
    /// <returns>The summary text.</returns>
    public override string ToString()
    {
        return "MADPackageExpCustom [getAD_Package_Exp_Custom_ID()=" + AD_Package_Exp_Custom_ID
               + ", getClassname()=" + Classname + ", getName()=" + Name + ", getValue()=" + Value
               + "]";
    }
}
