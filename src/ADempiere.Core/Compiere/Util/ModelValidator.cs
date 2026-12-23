using Compiere.Model;
using Compiere.Model.Core;

namespace Compiere.Util;

/// <summary>
/// Model-validator contract with the table and document timing constants.
/// Port of <c>org.compiere.model.ModelValidator</c>.
/// </summary>
/// <remarks>
/// The <c>EVENTMODELVALIDATOR_*</c> reference-list constants (from <c>X_AD_Table_ScriptValidator</c>) are declared here with
/// the Java values because the generator does not emit them.
/// </remarks>
public interface ModelValidator
{
    /// <summary>Event model validator: table before new.</summary>
    public const string EVENTMODELVALIDATOR_TableBeforeNew = "TBN";

    /// <summary>Event model validator: table before change.</summary>
    public const string EVENTMODELVALIDATOR_TableBeforeChange = "TBC";

    /// <summary>Event model validator: table before delete.</summary>
    public const string EVENTMODELVALIDATOR_TableBeforeDelete = "TBD";

    /// <summary>Event model validator: table after new.</summary>
    public const string EVENTMODELVALIDATOR_TableAfterNew = "TAN";

    /// <summary>Event model validator: table after change.</summary>
    public const string EVENTMODELVALIDATOR_TableAfterChange = "TAC";

    /// <summary>Event model validator: table after delete.</summary>
    public const string EVENTMODELVALIDATOR_TableAfterDelete = "TAD";

    /// <summary>Event model validator: table after new replication.</summary>
    public const string EVENTMODELVALIDATOR_TableAfterNewReplication = "TANR";

    /// <summary>Event model validator: table after change replication.</summary>
    public const string EVENTMODELVALIDATOR_TableAfterChangeReplication = "TACR";

    /// <summary>Event model validator: table before delete replication.</summary>
    public const string EVENTMODELVALIDATOR_TableBeforeDeleteReplication = "TBDR";

    /// <summary>Event model validator: document before prepare.</summary>
    public const string EVENTMODELVALIDATOR_DocumentBeforePrepare = "DBPR";

    /// <summary>Event model validator: document before void.</summary>
    public const string EVENTMODELVALIDATOR_DocumentBeforeVoid = "DBVO";

    /// <summary>Event model validator: document before close.</summary>
    public const string EVENTMODELVALIDATOR_DocumentBeforeClose = "DBCL";

    /// <summary>Event model validator: document before reactivate.</summary>
    public const string EVENTMODELVALIDATOR_DocumentBeforeReactivate = "DBAC";

    /// <summary>Event model validator: document before reverse correct.</summary>
    public const string EVENTMODELVALIDATOR_DocumentBeforeReverseCorrect = "DBRC";

    /// <summary>Event model validator: document before reverse accrual.</summary>
    public const string EVENTMODELVALIDATOR_DocumentBeforeReverseAccrual = "DBRA";

    /// <summary>Event model validator: document before complete.</summary>
    public const string EVENTMODELVALIDATOR_DocumentBeforeComplete = "DBCO";

    /// <summary>Event model validator: document after prepare.</summary>
    public const string EVENTMODELVALIDATOR_DocumentAfterPrepare = "DAPR";

    /// <summary>Event model validator: document after complete.</summary>
    public const string EVENTMODELVALIDATOR_DocumentAfterComplete = "DACO";

    /// <summary>Event model validator: document after void.</summary>
    public const string EVENTMODELVALIDATOR_DocumentAfterVoid = "DAVO";

    /// <summary>Event model validator: document after close.</summary>
    public const string EVENTMODELVALIDATOR_DocumentAfterClose = "DACL";

    /// <summary>Event model validator: document after reactivate.</summary>
    public const string EVENTMODELVALIDATOR_DocumentAfterReactivate = "DAAC";

    /// <summary>Event model validator: document after reverse correct.</summary>
    public const string EVENTMODELVALIDATOR_DocumentAfterReverseCorrect = "DARC";

    /// <summary>Event model validator: document after reverse accrual.</summary>
    public const string EVENTMODELVALIDATOR_DocumentAfterReverseAccrual = "DARA";

    /// <summary>Event model validator: document before post.</summary>
    public const string EVENTMODELVALIDATOR_DocumentBeforePost = "DBPO";

    /// <summary>Event model validator: document after post.</summary>
    public const string EVENTMODELVALIDATOR_DocumentAfterPost = "DAPO";

    /// <summary>Type: before new.</summary>
    public const int TYPE_BEFORE_NEW = 1;

    /// <summary>Type: new.</summary>
    public const int TYPE_NEW = 1;

    /// <summary>Change type: new.</summary>
    public const int CHANGETYPE_NEW = 1;

    /// <summary>Type: after new.</summary>
    public const int TYPE_AFTER_NEW = 4;

    /// <summary>Type: after new replication.</summary>
    public const int TYPE_AFTER_NEW_REPLICATION = 7;

    /// <summary>Type: before change.</summary>
    public const int TYPE_BEFORE_CHANGE = 2;

    /// <summary>Type: change.</summary>
    public const int TYPE_CHANGE = 2;

    /// <summary>Change type: change.</summary>
    public const int CHANGETYPE_CHANGE = 2;

    /// <summary>Type: after change.</summary>
    public const int TYPE_AFTER_CHANGE = 5;

    /// <summary>Type: after change replication.</summary>
    public const int TYPE_AFTER_CHANGE_REPLICATION = 8;

    /// <summary>Type: before delete.</summary>
    public const int TYPE_BEFORE_DELETE = 3;

    /// <summary>Type: delete.</summary>
    public const int TYPE_DELETE = 3;

    /// <summary>Change type: delete.</summary>
    public const int CHANGETYPE_DELETE = 3;

    /// <summary>Type: after delete.</summary>
    public const int TYPE_AFTER_DELETE = 6;

    /// <summary>Type: before delete replication.</summary>
    public const int TYPE_BEFORE_DELETE_REPLICATION = 9;

    /// <summary>Timing: before prepare.</summary>
    public const int TIMING_BEFORE_PREPARE = 1;

    /// <summary>Doc timing: before prepare.</summary>
    public const int DOCTIMING_BEFORE_PREPARE = 1;

    /// <summary>Timing: before void.</summary>
    public const int TIMING_BEFORE_VOID = 2;

    /// <summary>Timing: before close.</summary>
    public const int TIMING_BEFORE_CLOSE = 3;

    /// <summary>Timing: before reactivate.</summary>
    public const int TIMING_BEFORE_REACTIVATE = 4;

    /// <summary>Timing: before reverse correct.</summary>
    public const int TIMING_BEFORE_REVERSECORRECT = 5;

    /// <summary>Timing: before reverse accrual.</summary>
    public const int TIMING_BEFORE_REVERSEACCRUAL = 6;

    /// <summary>Timing: before complete.</summary>
    public const int TIMING_BEFORE_COMPLETE = 7;

    /// <summary>Timing: after prepare.</summary>
    public const int TIMING_AFTER_PREPARE = 8;

    /// <summary>Timing: after complete.</summary>
    public const int TIMING_AFTER_COMPLETE = 9;

    /// <summary>Doc timing: after complete.</summary>
    public const int DOCTIMING_AFTER_COMPLETE = 9;

    /// <summary>Timing: after void.</summary>
    public const int TIMING_AFTER_VOID = 10;

    /// <summary>Timing: after close.</summary>
    public const int TIMING_AFTER_CLOSE = 11;

    /// <summary>Timing: after reactivate.</summary>
    public const int TIMING_AFTER_REACTIVATE = 12;

    /// <summary>Timing: after reverse correct.</summary>
    public const int TIMING_AFTER_REVERSECORRECT = 13;

    /// <summary>Timing: after reverse accrual.</summary>
    public const int TIMING_AFTER_REVERSEACCRUAL = 14;

    /// <summary>Timing: before post.</summary>
    public const int TIMING_BEFORE_POST = 15;

    /// <summary>Timing: after post.</summary>
    public const int TIMING_AFTER_POST = 16;

    /// <summary>Timing: prepare post.</summary>
    public const int TIMING_PREPAREPOST = 17;

    /// <summary>The event-validator code by model-change type.</summary>
    string[] TableEventValidators { get; }

    /// <summary>The event-validator code by document timing.</summary>
    string[] DocumentEventValidators { get; }

    /// <summary>Initialises the validator for a client.</summary>
    /// <remarks>Documented deviation: <c>ModelValidationEngine</c> (797 lines, needs <c>MBPartner</c>/<c>MRule</c>/<c>MSystem</c>)
    /// is not ported yet, so the engine parameter is typed <see cref="object"/>.</remarks>
    void Initialize(object engine, MClient? client);

    /// <summary>The client the validator applies to.</summary>
    int GetAD_Client_ID();

    /// <summary>Login hook, returning an error message or <see langword="null"/>.</summary>
    string? Login(int adOrgId, int adRoleId, int adUserId);

    /// <summary>Model-change hook, returning an error message or <see langword="null"/>.</summary>
    string? ModelChange(PO po, int type);

    /// <summary>Document validate hook, returning an error message or <see langword="null"/>.</summary>
    string? DocValidate(PO po, int timing);
}
