# Keeps the scratch csproj's Compile list in sync with the files on disk (Assets/_Project/Scripts, non-Editor folders).
use strict; use warnings; use File::Find;
my ($b, $proj, $mode) = @ARGV; $mode //= "runtime";
open my $f, '<:raw', $proj or die; local $/; my $x = <$f>; close $f;

my %have; my $removed = 0;
my $keep = sub {
    my ($whole, $p) = @_;
    if (-e $p) { $have{lc $p} = 1; return $whole; }
    $removed++; return '';
};
$x =~ s{(\s*<Compile Include="([^"]+)"\s*/>)}{$keep->($1, $2)}ge;

my @add;
find(sub {
    return unless $_ =~ m{\.cs\z};
    my $p = $File::Find::name;
    $p =~ tr{\\}{/};
    my $isEditor = $p =~ m{/Editor/};
    return if ($mode eq "editor") != !!$isEditor;
    push @add, $p unless $have{lc $p};
}, "$b/Assets/_Project");

my $ins = join '', map { qq{\n    <Compile Include="$_" />} } sort @add;
$x =~ s{(<ItemGroup>)(\s*<Compile )}{$1$ins$2};
open my $o, '>:raw', $proj or die; print $o $x; close $o;
print "removed $removed missing, added " . scalar(@add) . " new\n";
print "  + $_\n" for @add;
