namespace AnimalCompany.GameGen
{
	public interface IGenerationNode
	{
		NodeGenerationResponse Generate(Socket source, Generator generator);
	}
}
