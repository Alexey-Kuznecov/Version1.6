
namespace UnityCommander.Index.Tests.Indexing.Data;

internal static class TestPaths
{
    public const string Root = @"C:\Test";

    public const string FolderA = Root + @"\FolderA";
    public const string FolderB = Root + @"\FolderB";

    public const string FileA = Root + @"\FileA.txt";
    public const string FileB = Root + @"\FileB.txt";
    public const string FileC = Root + @"\FileC.txt";
    public const string FileD = Root + @"\FileD.txt";

    public const string FileE = Root + @"\FileE.txt";
    public const string FileF = Root + @"\FileF.txt";

    public const string FolderAFile1 = FolderA + @"\File1.txt";
    public const string FolderAFile2 = FolderA + @"\File2.txt";

    public const string FolderASubFolder = FolderA + @"\SubFolder";
    public const string FolderASubFile = FolderASubFolder + @"\File.txt";

    public const string FolderBFile1 = FolderB + @"\File1.txt";


    public const string FolderARenamed = Root + @"\FolderA_Renamed";
    public const string FolderARenamedAgain = Root + @"\FolderA_RenamedAgain";

    public const string FolderARenamedFile1 = FolderARenamed + @"\File1.txt";
}