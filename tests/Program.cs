using System;
using System.Linq;
using VendingMachines;

int checks = 0;
void Check(bool ok)
{
    if (!ok) throw new Exception($"Check {checks + 1} failed");
    checks++;
}
Check(Rules.Price(3, 0, 15, 3) == 3000);
Check(Rules.Price(3, 1, 15, 3) == 3500);
Check(Rules.Price(5, 50, 15, 3) == 15000);
Check(Rules.Needed(30002, 3, 0, 0, 0) == 30000);
Check(Rules.Needed(30002, 3, 1, 0, 0) == 20000);
Check(Rules.Needed(30000, 3, 1, 9000, 3500) == 15500);
Check(Rules.Needed(30000, 3, 1, 10000, 25000) == 10000);
Check(Rules.Needed(30000, 3, 3, 0, 0) == 0);
Check(!Rules.Deposit(0, 5001, 15000, 10000, out _));
Check(Rules.Deposit(1, 5000, 15000, 10000, out var credit) && credit == 5001);
Check(!Rules.Deposit(credit, 0, 0, 0, out _));
Check(!Rules.Deposit(1 << 24, 1, 10, 0, out _));
Check(!Rules.Pay(ref credit, 6000, _ => throw new Exception()));
Check(!Rules.Pay(ref credit, 4000, _ => false) && credit == 5001);
Check(Rules.Pay(ref credit, 4000, change => change == 1001) && credit == 0);
Check(!Rules.Pay(ref credit, 4000, _ => throw new Exception()));
credit = 123;
Check(Rules.Pay(ref credit, 0, n => n == 123) && credit == 0);
credit = 3000;
Check(Rules.Pay(ref credit, 3000, change => change == 0));
Check(Rules.Free(1, 34) && !Rules.Free(3, 35) && Rules.Free(4, 99));
var prizes = Enumerable.Range(0, 100).Select(i => Rules.Prize(55, 20, 25, i, i % 5)).ToArray();
Check(prizes.Count(p => p < Product.Mystery) == 55 && prizes.Count(p => p == Product.Change) == 20 && prizes.Count(p => p == Product.Duck) == 25);
Check(Rules.Prize(0, 0, 0, 0, 0) == Product.Duck && Rules.Prize(0, 7, 0, 6, 3) == Product.Change);
Check(Rules.Needed(1000, 0, 0, 0, 0) == long.MaxValue);
Check(Rules.Needed(30000, 3, 2, 10000, 10000) == 0);
Check(Enumerable.Range(0, 100).Count(i => Rules.Free(1, i)) == 35);
Check(Enumerable.Range(0, 100).All(i => Rules.Free(4, i)));
Check(Enumerable.Range(0, 5).Select(i => Rules.Prize(1, 0, 0, 0, i)).Distinct().Count() == 5);
for (int amount = 1; amount <= 100000; amount += 137)
{
    int paid = 0;
    Check(Rules.Deposit(0, amount, amount, 0, out var first));
    int price = Math.Min(4000, amount);
    Check(Rules.Pay(ref first, price, n => { paid = n; return true; }) && first == 0 && paid + price == amount);
    if (paid > 0)
    {
        Check(Rules.Deposit(0, paid, paid, 0, out int second));
        Check(Rules.Pay(ref second, 0, refund => refund == paid) && second == 0);
    }
}
Check(Enumerable.Range(0, 9).Where(i => !Rules.Usable((Product)i)).SequenceEqual(new[] { (int)Product.Change, (int)Product.Duck }));
// Breakdowns: the table, the setting and its cap.
Check(new[] { 5000, 5001, 15000, 15001, 30000, 30001 }.Select(c => Rules.Risk(c, true, 100)).SequenceEqual(new[] { 0, 20, 20, 40, 40, 60 }));
Check(new[] { 5000, 5001, 15001, 30001 }.Select(c => Rules.Risk(c, false, 100)).SequenceEqual(new[] { 0, 40, 60, 80 }));
Check(Rules.Risk(90000, false, 0) == 0 && Rules.Risk(90000, false, 200) == 100 && Rules.Risk(10000, true, 50) == 10);
Check(Rules.Lost(38000, 50) == 19000 && Rules.Lost(5001, 50) == 2500 && Rules.Lost(1 << 24, 100) == 1 << 24);
// Whatever a breakdown takes, the loot still loose covers the quota: the guard never counts the credit.
var random = new Random(166);
for (int level = 0; level < 2000; level++)
{
    long need = random.Next(5000, 60000);
    var loot = Enumerable.Range(0, random.Next(3, 20)).Select(_ => random.Next(100, 30000)).ToList();
    if (loot.Sum(x => (long)x) < need) continue;
    int balance = 0, losses = random.Next(10, 101);
    for (int step = 0; step < 60 && loot.Count > 0; step++)
    {
        int at = random.Next(loot.Count);
        if (Rules.Deposit(balance, loot[at], loot.Sum(x => (long)x), need, out balance)) loot.RemoveAt(at);
        if (balance > 0 && random.Next(3) == 0)
        {
            int kept = balance - (random.Next(2) == 0 ? Rules.Lost(balance, losses) : 0);
            if (kept > 0) loot.Add(kept);
            balance = 0;
        }
        Check(loot.Sum(x => (long)x) >= need);
    }
}
Console.WriteLine($"{checks} checks passed.");
