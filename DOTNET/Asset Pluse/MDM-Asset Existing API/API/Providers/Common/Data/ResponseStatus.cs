namespace Providers.Common.Data
{
    public enum ResponseStatus
    {
        Failed = 1,
        Success = 200,
        successful_completion = 00000,
        Duplicate = 23505,
        Exception = 22001,
        connection_exception = 08000,
        data_exception = 22000,
        integrity_constraint_violation = 23000,
        unique_violation = 23505,
        invalid_json_text = 22032,
        no_data_found = 0002,
        plpgsql_error = 0000,
        internal_error = 000,
        Upload = 011,
        InProcess = 000100,
    }
}