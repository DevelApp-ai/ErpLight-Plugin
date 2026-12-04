using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Products.Entities;

/// <summary>
/// Product hierarchy (DMR Vol 1 subject area 3-x Product, TDS v2.0 §5,
/// milestone M7): the catalog entry with commercial attributes, specialized
/// table-per-hierarchy into <see cref="Good"/> (physical item) and
/// <see cref="Service"/>.
/// </summary>
public abstract class Product : Entity
{
    /// <summary>Stock-keeping unit / stable business identifier.</summary>
    public string ProductNumber { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>List unit price in the sales currency.</summary>
    public decimal UnitPrice { get; set; }

    public bool IsDiscontinued { get; set; }

    /// <summary>Category the product is filed under (products schema FK).</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Brand of the product (products schema FK).</summary>
    public Guid BrandId { get; set; }
}

/// <summary>A physical product that can be stocked, shipped and weighed.</summary>
public class Good : Product
{
    /// <summary>Shipping weight in kilograms.</summary>
    public decimal? WeightKg { get; set; }

    /// <summary>Package dimensions, e.g. "30x20x10".</summary>
    public string? DimensionsCm { get; set; }
}

/// <summary>A non-physical product delivered as effort or access.</summary>
public class Service : Product
{
    /// <summary>Standard delivery effort in hours.</summary>
    public int? DurationHours { get; set; }

    /// <summary>Delivery terms of the service.</summary>
    public string? DeliveryTerms { get; set; }
}

/// <summary>Catalog category; the optional parent reference builds a tree.</summary>
public class ProductCategory : Entity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Parent category for a category tree (null = root).</summary>
    public Guid? ParentCategoryId { get; set; }
}

/// <summary>Brand a product is sold under.</summary>
public class Brand : Entity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}

/// <summary>A distinguishing feature that can be attached to products.</summary>
public class ProductFeature : Entity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}

/// <summary>
/// A component of an assembly product (bill of materials): which product
/// goes into which product and in what quantity.
/// </summary>
public class ProductComponent : Entity
{
    /// <summary>The product being assembled.</summary>
    public Guid AssemblyProductId { get; set; }

    /// <summary>The product used as a component.</summary>
    public Guid ComponentProductId { get; set; }

    public int Quantity { get; set; }
}

/// <summary>
/// A list price for a product valid for a period (DMR base price); the
/// current price is the row with the latest FromDate and null ThruDate.
/// </summary>
public class BasePrice : Entity
{
    /// <summary>The priced product (products schema FK).</summary>
    public Guid ProductId { get; set; }

    public decimal Price { get; set; }

    /// <summary>ISO 4217 currency code.</summary>
    public string CurrencyCode { get; set; } = string.Empty;

    public DateTime FromDate { get; set; }

    public DateTime? ThruDate { get; set; }
}
