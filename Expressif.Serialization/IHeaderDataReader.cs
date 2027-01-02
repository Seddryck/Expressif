using System.Data;

namespace Expressif.Serialization;

/// <summary>Identifies a tabular reader whose first row may supply column names.</summary>
public interface IHeaderDataReader : IDataReader
{
    bool HeadersAreRows { get; }
}
