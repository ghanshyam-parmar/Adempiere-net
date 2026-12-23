using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Resource type (time slot / date slot availability).
/// Port of <c>org.compiere.model.MResourceType</c>.
/// </summary>
public class MResourceType : X_S_ResourceType
{
    private static readonly CCache<int, MResourceType> s_cache = new(Table_Name, 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MResourceType));

    /// <summary>The cached resource type, or <see langword="null"/>.</summary>
    public static MResourceType? Get(IDictionary<string, object?> ctx, int sResourceTypeId)
    {
        if (sResourceTypeId <= 0)
        {
            return null;
        }

        var type = s_cache.Get(sResourceTypeId);
        if (type is null)
        {
            type = new MResourceType(ctx, sResourceTypeId, null);
            if (type.GetID() == sResourceTypeId)
            {
                s_cache.Put(sResourceTypeId, type);
            }
        }

        return type;
    }

    /// <summary>Loads a resource type by ID.</summary>
    public MResourceType(IDictionary<string, object?> ctx, int sResourceTypeId, string? trxName = null)
        : base(ctx, sResourceTypeId, trxName)
    {
    }

    /// <summary>Creates a resource type from the current reader row.</summary>
    public MResourceType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (IsTimeSlot == "Y")
        {
            var start = TimeSlotStart;
            if (start is null)
            {
                throw new FillMandatoryException(COLUMNNAME_TimeSlotStart);
            }

            var end = TimeSlotEnd;
            if (end is null)
            {
                throw new FillMandatoryException(COLUMNNAME_TimeSlotEnd);
            }

            if (start.Value.CompareTo(end.Value) >= 0)
            {
                throw new AdempiereException("@TimeSlotStart@ > @TimeSlotEnd@");
            }
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return false;
        }

        // Update products.
        if (!newRecord)
        {
            var products = MProduct.Get(GetCtx(), "S_Resource_ID IN "
                                                 + "(SELECT S_Resource_ID FROM S_Resource WHERE S_ResourceType_ID="
                                                 + Get_ValueAsInt(GetColumnIndex("S_ResourceType_ID")) + ")",
                Get_TrxName());
            foreach (var product in products)
            {
                if (product.SetResource(this))
                {
                    product.SaveEx(Get_TrxName());
                }
            }
        }

        return success;
    }

    /// <summary>The start of the working day for a date.</summary>
    public DateTime? GetDayStart(DateTime? date)
        => IsTimeSlot == "Y"
            ? TimeUtil.GetDayBorder(date ?? DateTime.MinValue, TimeSlotStart, false)
            : TimeUtil.GetDayBorder(date ?? DateTime.MinValue, null, false);

    /// <summary>The end of the working day for a date.</summary>
    public DateTime? GetDayEnd(DateTime? date)
        => IsTimeSlot == "Y"
            ? TimeUtil.GetDayBorder(date ?? DateTime.MinValue, TimeSlotEnd, true)
            : TimeUtil.GetDayBorder(date ?? DateTime.MinValue, null, true);

    /// <summary>The duration of a working day in milliseconds.</summary>
    public long GetDayDurationMillis()
        => IsTimeSlot == "Y"
            ? (long)(TimeSlotEnd!.Value - TimeSlotStart!.Value).TotalMilliseconds
            : 24 * 60 * 60 * 1000; // 24 hours

    /// <summary>The number of working hours per day.</summary>
    public int GetTimeSlotHours()
    {
        long hours;
        if (IsTimeSlot == "Y")
        {
            hours = (long)(TimeSlotEnd!.Value - TimeSlotStart!.Value).TotalHours;
        }
        else
        {
            hours = 24;
        }

        return (int)hours;
    }

    /// <summary>The number of available days per week.</summary>
    public int GetAvailableDaysWeek()
    {
        var availableDays = 0;
        if (IsDateSlot == "Y")
        {
            if (OnMonday == "Y") availableDays += 1;
            if (OnTuesday == "Y") availableDays += 1;
            if (OnThursday == "Y") availableDays += 1;
            if (OnWednesday == "Y") availableDays += 1;
            if (OnFriday == "Y") availableDays += 1;
            if (OnSaturday == "Y") availableDays += 1;
            if (OnSunday == "Y") availableDays += 1;
        }
        else
        {
            availableDays = 7;
        }

        return availableDays;
    }

    /// <summary>Whether the type is available on a date.</summary>
    public bool IsDayAvailable(DateTime? dateTime)
    {
        if (IsActive != "Y")
        {
            return false;
        }

        if (IsDateSlot != "Y")
        {
            return true;
        }

        var dayOfWeek = (dateTime ?? DateTime.MinValue).DayOfWeek;
        var retValue = false;
        switch (dayOfWeek)
        {
            case DayOfWeek.Sunday:
                retValue = OnSunday == "Y";
                break;
            case DayOfWeek.Monday:
                retValue = OnMonday == "Y";
                break;
            case DayOfWeek.Tuesday:
                retValue = OnTuesday == "Y";
                break;
            case DayOfWeek.Wednesday:
                retValue = OnWednesday == "Y";
                break;
            case DayOfWeek.Thursday:
                retValue = OnThursday == "Y";
                break;
            case DayOfWeek.Friday:
                retValue = OnFriday == "Y";
                break;
            case DayOfWeek.Saturday:
                retValue = OnSaturday == "Y";
                break;
        }

        return retValue;
    }

    /// <summary>Whether the type has any availability.</summary>
    public bool IsAvailable()
    {
        if (IsActive != "Y")
        {
            return false;
        }

        return GetAvailableDaysWeek() > 0 && GetTimeSlotHours() > 0;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("MResourceType[")
            .Append(GetID())
            .Append(",Value=").Append(Value)
            .Append(",Name=").Append(Name);
        if (IsTimeSlot == "Y")
        {
            var df = new SimpleDateFormat("HH:mm:ss");
            sb.Append(",TimeSlot=");
            var start = TimeSlotStart;
            var end = TimeSlotEnd;
            sb.Append(start is not null ? df.Format(start.Value) : " - ");
            sb.Append('-');
            sb.Append(end is not null ? df.Format(end.Value) : " - ");
        }

        if (IsDateSlot == "Y")
        {
            sb.Append(",DaySlot=")
                .Append(OnMonday == "Y" ? "M" : "-")
                .Append(OnTuesday == "Y" ? "T" : "-")
                .Append(OnWednesday == "Y" ? "W" : "-")
                .Append(OnThursday == "Y" ? "T" : "-")
                .Append(OnFriday == "Y" ? "F" : "-")
                .Append(OnSaturday == "Y" ? "S" : "-")
                .Append(OnSunday == "Y" ? "S" : "-");
        }

        return sb.Append(']').ToString();
    }
}
