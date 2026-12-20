namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public class Bag : System.Collections.IEnumerable
{
    public void Add(Type type)
    {
    }

    public System.Collections.IEnumerator GetEnumerator()
        => throw new NotImplementedException();
}

public class UseBagWithCollectionExpression
{
    public void Invoke()
    {
        Bag bag = [typeof(int)];
        bag.Add(typeof(string));
    }
}
