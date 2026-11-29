# Copies Unity's generated Assembly-CSharp.csproj into a build folder with absolute paths and its own output dirs.
# Used by run.ps1 (AI-written dev tool). usage: perl make.pl <Client/1_backup dir> <work dir>
use strict; use warnings;
my ($b, $s) = @ARGV;
open my $f, "<:raw", "$b/Assembly-CSharp.csproj" or die "Assembly-CSharp.csproj not found: open the project in Unity once to generate it\n";
local $/; my $x = <$f>; close $f;

sub absolute {
    my ($p) = @_;
    $p =~ tr{\\}{/};
    return $p =~ /^[A-Za-z]:/ ? $p : "$b/$p";
}
$x =~ s{<Compile Include="([^"]+)"}{'<Compile Include="' . absolute($1) . '"'}ge;
$x =~ s{<HintPath>([^<]+)}{'<HintPath>' . absolute($1)}ge;
$x =~ s{<OutputPath>[^<]*</OutputPath>}{<OutputPath>$s/out/</OutputPath>};
$x =~ s{<BaseIntermediateOutputPath>[^<]*</BaseIntermediateOutputPath>}{<BaseIntermediateOutputPath>$s/obj/</BaseIntermediateOutputPath>};
$x =~ s{<Analyzer Include="[^"]*"\s*/>}{}g;   # IDE analyzers not needed for a compile check

open my $o, ">:raw", "$s/Client.csproj" or die; print $o $x; close $o;
print "ok\n";
