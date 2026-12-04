.PHONY: all debug release clean test

all: release

debug:
	dotnet build ReClass.NET.sln -c Debug

release:
	dotnet build ReClass.NET.sln -c Release

test:
	dotnet test ReClass.NET.sln

clean:
	dotnet clean ReClass.NET.sln
