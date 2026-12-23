CREATE OR ALTER PROCEDURE dbo.GetAllProducts
AS
BEGIN
	SET NOCOUNT ON;

	SELECT
		Id,
		Name,
		Description,
		Price,
		CreatedDate
	FROM dbo.Products
	ORDER BY Id;
END;
GO
