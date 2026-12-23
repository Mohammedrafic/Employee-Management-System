using Employee_Management_System.Models;

namespace Employee_Management_System.Business.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<Product>> GetAllProductsAsync(
        CancellationToken cancellationToken = default);

    Task<Product?> GetProductByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<Product> CreateProductAsync(
        Product product,
        CancellationToken cancellationToken = default);

    Task<Product?> UpdateProductAsync(
        int id,
        Product product,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteProductAsync(
        int id,
        CancellationToken cancellationToken = default);
}
