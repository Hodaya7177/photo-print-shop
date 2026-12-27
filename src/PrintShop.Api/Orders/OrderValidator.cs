namespace PrintShop.Api.Orders;

public static class OrderValidator
{
    // Returns all the problems in the request. An empty list means the request is valid.
    public static List<(string Field, string Message)> Validate(CreateOrderRequest request)
    {
        var errors = new List<(string Field, string Message)>();

        if (request.RequestId is null || request.RequestId == Guid.Empty)
            errors.Add(("requestId", "requestId is required and cannot be empty."));

        if (string.IsNullOrWhiteSpace(request.CustomerName))
            errors.Add(("customerName", "customerName is required."));

        if (request.Photos is null || request.Photos.Count == 0)
        {
            errors.Add(("photos", "An order must have at least one photo."));
            return errors;
        }

        for (var i = 0; i < request.Photos.Count; i++)
        {
            var photo = request.Photos[i];

            if (photo is null)
            {
                errors.Add(($"photos[{i}]", "A photo cannot be null."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(photo.FileName))
                errors.Add(($"photos[{i}].fileName", "fileName is required."));

            if (string.IsNullOrWhiteSpace(photo.Size))
                errors.Add(($"photos[{i}].size", "size is required."));

            if (photo.Copies <= 0)
                errors.Add(($"photos[{i}].copies", "copies must be greater than 0."));
        }

        return errors;
    }
}
