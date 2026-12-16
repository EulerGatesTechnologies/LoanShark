import { ButtonV1 as FluentButton, TextV1 as FluentText } from '@fluentui/react-native';
import React, { useState } from 'react';
import {
  Image,
  ScrollView,
  StatusBar,
  StyleSheet,
  TextInput,
  View,
} from 'react-native';
import {
  SafeAreaProvider,
  SafeAreaView,
} from 'react-native-safe-area-context';

type Language = 'en' | 'zu';

const colors = {
  canvas: '#101114',
  surface: '#191a1f',
  raised: '#222329',
  border: '#45464c',
  text: '#f5f0e7',
  muted: '#c9c2b5',
  gold: '#e2bd68',
  goldHover: '#f0cf82',
  goldText: '#17140e',
  notice: '#272113',
  noticeBorder: '#9a7c3e',
  success: '#14251d',
  successBorder: '#537b62',
};

const copy = {
  en: {
    logoAlt: 'EulerGates Technologies logo',
    welcome: 'A simple way to explore peer lending',
    title: 'PeerToPeerLending',
    intro: 'Explore how a request can fit sample lending offers.',
    demoOnly: 'Demonstration only.',
    demoNotice: 'No money moves here. A match is not a loan approval or financial advice.',
    communityRule: 'Community protection rule.',
    communityDetail: 'Offers above 20% per year are excluded from these sample results.',
    offline: 'Offline sample. Changes stay on this screen and reset when the app closes.',
    sampleTitle: 'Explore sample matches',
    sampleDescription: 'Adjust the request to see which synthetic offers fit and why.',
    request: 'Sample request',
    requestAmount: 'Requested amount (R)',
    maximumRate: 'Maximum annual rate (%)',
    requestTerm: 'Loan term (months)',
    region: 'Area',
    purpose: 'Purpose',
    findMatches: 'Find sample matches',
    validationError: 'Enter an amount above R0, a rate from 0% to 20%, and a whole-number term from 1 to 120 months.',
    noMatches: 'No sample offers fit these details. Try changing the amount, rate, term, area, or purpose.',
    matchAmount: 'Possible amount',
    annualRate: 'Offer rate',
    term: 'Maximum term',
    months: 'months',
    reasonCovered: 'The offer covers the requested amount.',
    reasonPartial: 'The offer covers part of the requested amount.',
    reasonExactTerm: 'The loan term matches.',
    reasonCoveredTerm: 'The offer allows this loan term.',
    reasonRate: 'The stated rate is within the request limit.',
    reasonRegion: 'The offer and request name the same area.',
    reasonFlexibleRegion: 'The offer is open to any area.',
    reasonPurpose: 'The purpose matches.',
    reasonGeneralPurpose: 'The offer is for a general purpose.',
    footer: 'Feasibility MVP — not a financial service.',
    languageNote: 'isiZulu wording is an MVP translation and needs review by fluent speakers.',
    poweredBy: 'Powered by',
  },
  zu: {
    logoAlt: 'Ilogo ye-EulerGates Technologies',
    welcome: 'Indlela elula yokuhlola ukubolekana kontanga',
    title: 'PeerToPeerLending',
    intro: 'Hlola ukuthi isicelo singahambisana kanjani nezithembiso eziyisibonelo.',
    demoOnly: 'Umboniso kuphela.',
    demoNotice: 'Akukho mali edluliswayo. Ukuhambisana akusho ukugunyazwa kwemalimboleko noma iseluleko sezimali.',
    communityRule: 'Umthetho wokuvikela umphakathi.',
    communityDetail: 'Izithembiso ezingaphezu kuka-20% ngonyaka azifakwa kule miphumela yesibonelo.',
    offline: 'Isibonelo esingaxhunyiwe. Okushintshayo kuhlala kulesi sikrini bese kuyasuswa uma uvala uhlelo.',
    sampleTitle: 'Hlola okufanayo kwesibonelo',
    sampleDescription: 'Shintsha imininingwane yesicelo ukuze ubone ukuthi yiziphi izithembiso eziyisibonelo ezihambisanayo nokuthi kungani.',
    request: 'Isicelo sesibonelo',
    requestAmount: 'Inani eliceliwe (R)',
    maximumRate: 'Izinga eliphezulu lonyaka (%)',
    requestTerm: 'Isikhathi semalimboleko (izinyanga)',
    region: 'Indawo',
    purpose: 'Inhloso',
    findMatches: 'Thola okufanayo kwesibonelo',
    validationError: 'Faka inani elingaphezu kuka-R0, izinga eliphakathi kuka-0% no-20%, nesikhathi esiyinombolo ephelele yezinyanga ezingu-1 kuya kwezingu-120.',
    noMatches: 'Azikho izithembiso zesibonelo ezihambisana nale mininingwane. Zama ukushintsha inani, izinga, isikhathi, indawo noma inhloso.',
    matchAmount: 'Inani elingase lihambisane',
    annualRate: 'Izinga lesithembiso',
    term: 'Isikhathi esiphezulu',
    months: 'izinyanga',
    reasonCovered: 'Isithembiso sihlanganisa inani eliceliwe.',
    reasonPartial: 'Isithembiso sihlanganisa ingxenye yenani eliceliwe.',
    reasonExactTerm: 'Isikhathi semalimboleko siyafana.',
    reasonCoveredTerm: 'Isithembiso sivumela lesi sikhathi.',
    reasonRate: 'Izinga elishiwo lingaphansi komkhawulo wesicelo.',
    reasonRegion: 'Isicelo nesithembiso zisho indawo efanayo.',
    reasonFlexibleRegion: 'Isithembiso sivulekele noma iyiphi indawo.',
    reasonPurpose: 'Inhloso iyafana.',
    reasonGeneralPurpose: 'Isithembiso senzelwe inhloso evamile.',
    footer: 'I-MVP yokuhlola — akuyona isevisi yezezimali.',
    languageNote: 'Ukuhumusha kwesiZulu kusengumboniso; makubuyekezwe izikhulumi zesiZulu.',
    poweredBy: 'Powered by',
  },
} as const;

type CopyKey = keyof typeof copy.en;

const sampleOffers = [
  {
    id: 'sample-offer-1',
    amount: 5000,
    annualRatePercent: 12,
    maximumTermMonths: 12,
    region: 'Durban',
    purpose: 'Home repairs',
  },
  {
    id: 'sample-offer-2',
    amount: 2500,
    annualRatePercent: 10,
    maximumTermMonths: 18,
    region: 'any',
    purpose: 'general',
  },
  {
    id: 'sample-offer-3',
    amount: 1000,
    annualRatePercent: 22,
    maximumTermMonths: 12,
    region: 'Durban',
    purpose: 'Home repairs',
  },
] as const;

type SampleMatch = {
  id: string;
  amount: number;
  annualRatePercent: number;
  maximumTermMonths: number;
  reasons: CopyKey[];
};

function AppContent() {
  const [language, setLanguage] = useState<Language>('en');
  const [requestedAmount, setRequestedAmount] = useState('4000');
  const [maximumRate, setMaximumRate] = useState('15');
  const [requestedTerm, setRequestedTerm] = useState('12');
  const [region, setRegion] = useState('Durban');
  const [purpose, setPurpose] = useState('Home repairs');
  const [matches, setMatches] = useState<SampleMatch[] | null>(null);
  const [message, setMessage] = useState('');
  const text = copy[language];
  const getText = (key: CopyKey) => text[key];

  const findMatches = () => {
    const request = {
      amount: Number(requestedAmount),
      maximumRatePercent: Number(maximumRate),
      termMonths: Number(requestedTerm),
    };

    if (
      !Number.isFinite(request.amount) ||
      !requestedAmount.trim() ||
      request.amount <= 0 ||
      !Number.isFinite(request.maximumRatePercent) ||
      !maximumRate.trim() ||
      request.maximumRatePercent < 0 ||
      request.maximumRatePercent > 20 ||
      !Number.isInteger(request.termMonths) ||
      !requestedTerm.trim() ||
      request.termMonths < 1 ||
      request.termMonths > 120 ||
      !region.trim() ||
      !purpose.trim()
    ) {
      setMatches(null);
      setMessage(text.validationError);
      return;
    }

    const eligibleOffers = sampleOffers
      .filter((offer) =>
        offer.amount > 0 &&
        offer.annualRatePercent <= 20 &&
        offer.annualRatePercent <= request.maximumRatePercent &&
        offer.maximumTermMonths >= request.termMonths &&
        (offer.region.trim().toLowerCase() === 'any' || offer.region.trim().toLowerCase() === region.trim().toLowerCase()) &&
        (offer.purpose.trim().toLowerCase() === 'general' || offer.purpose.trim().toLowerCase() === purpose.trim().toLowerCase())
      )
      .map((offer) => ({
        ...offer,
        amount: Math.min(request.amount, offer.amount),
        reasons: [
          offer.amount >= request.amount ? 'reasonCovered' : 'reasonPartial',
          offer.maximumTermMonths === request.termMonths ? 'reasonExactTerm' : 'reasonCoveredTerm',
          'reasonRate',
          offer.region.trim().toLowerCase() === region.trim().toLowerCase() ? 'reasonRegion' : 'reasonFlexibleRegion',
          offer.purpose.trim().toLowerCase() === purpose.trim().toLowerCase() ? 'reasonPurpose' : 'reasonGeneralPurpose',
        ] as CopyKey[],
      }))
      .sort((left, right) =>
        right.amount - left.amount ||
        left.annualRatePercent - right.annualRatePercent ||
        (left.id < right.id ? -1 : left.id > right.id ? 1 : 0)
      )
      .slice(0, 5);

    setMatches(eligibleOffers);
    setMessage(eligibleOffers.length === 0 ? text.noMatches : '');
  };

  return (
    <SafeAreaView style={styles.safeArea}>
      <ScrollView contentContainerStyle={styles.shell}>
        <View style={styles.masthead}>
          <Image
            source={require('./assets/egt-logo.png')}
            style={styles.logo}
            resizeMode="cover"
            accessible
            accessibilityLabel={text.logoAlt}
          />
          <View style={styles.brandCopy}>
            <FluentText style={styles.title} accessibilityRole="header">{text.title}</FluentText>
            <FluentText style={styles.intro}>{text.intro}</FluentText>
          </View>
        </View>

        <View style={styles.languageSwitch}>
          <FluentButton
            appearance={language === 'en' ? 'primary' : 'outline'}
            style={language === 'en' ? styles.primaryButton : styles.outlineButton}
            onClick={() => {
              setLanguage('en');
              setMessage('');
            }}
            accessibilityLabel="English"
            accessibilityState={{ selected: language === 'en' }}
          >
            <FluentText style={language === 'en' ? styles.primaryButtonText : styles.buttonText}>
              English
            </FluentText>
          </FluentButton>
          <FluentButton
            appearance={language === 'zu' ? 'primary' : 'outline'}
            style={language === 'zu' ? styles.primaryButton : styles.outlineButton}
            onClick={() => {
              setLanguage('zu');
              setMessage('');
            }}
            accessibilityLabel="isiZulu"
            accessibilityState={{ selected: language === 'zu' }}
          >
            <FluentText style={language === 'zu' ? styles.primaryButtonText : styles.buttonText}>
              isiZulu
            </FluentText>
          </FluentButton>
        </View>

        <View style={styles.notice} accessibilityRole="summary">
          <FluentText style={styles.noticeTitle}>{text.demoOnly}</FluentText>
          <FluentText style={styles.bodyText}>{text.demoNotice}</FluentText>
        </View>

        <View style={styles.notice} accessibilityRole="summary">
          <FluentText style={styles.noticeTitle}>{text.communityRule}</FluentText>
          <FluentText style={styles.bodyText}>{text.communityDetail}</FluentText>
        </View>

        <View style={styles.connectionBanner} accessibilityLiveRegion="polite">
          <FluentText style={styles.connectionText}>{text.offline}</FluentText>
        </View>

        <View style={styles.panel}>
          <FluentText style={styles.heading} accessibilityRole="header">{text.sampleTitle}</FluentText>
          <FluentText style={styles.bodyText}>{text.sampleDescription}</FluentText>
          <FluentText style={styles.sampleLabel}>{text.request}</FluentText>
          <View style={styles.fieldGroup}>
            <FluentText style={styles.fieldLabel}>{text.requestAmount}</FluentText>
            <TextInput
              value={requestedAmount}
              onChangeText={(value) => {
                setRequestedAmount(value);
                setMatches(null);
                setMessage('');
              }}
              style={styles.input}
              keyboardType="number-pad"
              accessibilityLabel={text.requestAmount}
            />
          </View>
          <View style={styles.fieldGroup}>
            <FluentText style={styles.fieldLabel}>{text.maximumRate}</FluentText>
            <TextInput
              value={maximumRate}
              onChangeText={(value) => {
                setMaximumRate(value);
                setMatches(null);
                setMessage('');
              }}
              style={styles.input}
              keyboardType="decimal-pad"
              accessibilityLabel={text.maximumRate}
            />
          </View>
          <View style={styles.fieldGroup}>
            <FluentText style={styles.fieldLabel}>{text.requestTerm}</FluentText>
            <TextInput
              value={requestedTerm}
              onChangeText={(value) => {
                setRequestedTerm(value);
                setMatches(null);
                setMessage('');
              }}
              style={styles.input}
              keyboardType="number-pad"
              accessibilityLabel={text.requestTerm}
            />
          </View>
          <View style={styles.fieldGroup}>
            <FluentText style={styles.fieldLabel}>{text.region}</FluentText>
            <TextInput
              value={region}
              onChangeText={(value) => {
                setRegion(value);
                setMatches(null);
                setMessage('');
              }}
              style={styles.input}
              autoCapitalize="words"
              maxLength={100}
              accessibilityLabel={text.region}
            />
          </View>
          <View style={styles.fieldGroup}>
            <FluentText style={styles.fieldLabel}>{text.purpose}</FluentText>
            <TextInput
              value={purpose}
              onChangeText={(value) => {
                setPurpose(value);
                setMatches(null);
                setMessage('');
              }}
              style={styles.input}
              autoCapitalize="sentences"
              maxLength={100}
              accessibilityLabel={text.purpose}
            />
          </View>
          <FluentButton
            appearance="primary"
            style={styles.primaryButton}
            onClick={findMatches}
            accessibilityLabel={text.findMatches}
          >
            <FluentText style={styles.primaryButtonText}>
              {text.findMatches}
            </FluentText>
          </FluentButton>

          {message && (
            <FluentText style={styles.feedback} accessibilityRole="alert">
              {message}
            </FluentText>
          )}

          {matches?.map((match) => (
            <View key={match.id} style={styles.matchCard}>
              <FluentText style={styles.matchTitle}>
                {text.matchAmount}: R{match.amount.toLocaleString('en-ZA')}
              </FluentText>
              <FluentText style={styles.bodyText}>
                {text.annualRate}: {match.annualRatePercent}% · {text.term}: {match.maximumTermMonths} {text.months}
              </FluentText>
              {match.reasons.map((reason) => (
                <FluentText key={reason} style={styles.reason}>
                  {getText(reason)}
                </FluentText>
              ))}
            </View>
          ))}
        </View>

        <View style={styles.footer}>
          <FluentText style={styles.footerText}>{text.footer}</FluentText>
          <FluentText style={styles.footerText}>{text.languageNote}</FluentText>
          <FluentText style={styles.poweredBy}>
            {text.poweredBy} <FluentText style={styles.companyName}>EulerGates Technologies</FluentText>
          </FluentText>
        </View>
      </ScrollView>
    </SafeAreaView>
  );
}

function App() {
  return (
    <SafeAreaProvider>
      <StatusBar barStyle="light-content" backgroundColor={colors.canvas} />
      <AppContent />
    </SafeAreaProvider>
  );
}

const styles = StyleSheet.create({
  safeArea: {
    flex: 1,
    backgroundColor: colors.canvas,
  },
  shell: {
    width: '100%',
    maxWidth: 760,
    alignSelf: 'center',
    paddingHorizontal: 20,
    paddingTop: 16,
    paddingBottom: 36,
    gap: 16,
  },
  masthead: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    marginBottom: 8,
  },
  logo: {
    width: 76,
    height: 76,
    borderRadius: 38,
    backgroundColor: colors.canvas,
    borderWidth: 1,
    borderColor: colors.border,
  },
  brandCopy: {
    flex: 1,
    minWidth: 0,
    gap: 3,
  },
  title: {
    color: colors.text,
    fontSize: 27,
    fontWeight: '700',
    lineHeight: 32,
  },
  intro: {
    color: colors.muted,
    fontSize: 16,
    lineHeight: 23,
  },
  languageSwitch: {
    flexDirection: 'row',
    gap: 10,
  },
  fieldGroup: {
    gap: 6,
  },
  fieldLabel: {
    color: colors.text,
    fontSize: 17,
    fontWeight: '600',
  },
  input: {
    minHeight: 56,
    paddingHorizontal: 14,
    borderWidth: 1,
    borderColor: '#8a7952',
    borderRadius: 9,
    backgroundColor: colors.raised,
    color: colors.text,
    fontSize: 18,
  },
  primaryButton: {
    minHeight: 52,
    justifyContent: 'center',
    borderRadius: 10,
    backgroundColor: colors.gold,
    borderColor: colors.gold,
    paddingHorizontal: 16,
  },
  outlineButton: {
    minHeight: 52,
    justifyContent: 'center',
    borderRadius: 10,
    backgroundColor: colors.surface,
    borderColor: colors.gold,
    borderWidth: 1,
    paddingHorizontal: 16,
  },
  buttonText: {
    color: colors.text,
    fontSize: 16,
    fontWeight: '600',
  },
  feedback: {
    color: '#ffc9c2',
    fontSize: 17,
    lineHeight: 25,
    fontWeight: '600',
  },
  primaryButtonText: {
    color: colors.goldText,
    fontSize: 16,
    fontWeight: '700',
  },
  notice: {
    gap: 4,
    padding: 16,
    borderWidth: 1,
    borderColor: colors.noticeBorder,
    borderRadius: 12,
    backgroundColor: colors.notice,
  },
  noticeTitle: {
    color: colors.goldHover,
    fontSize: 17,
    fontWeight: '700',
  },
  bodyText: {
    color: colors.text,
    fontSize: 17,
    lineHeight: 25,
  },
  connectionBanner: {
    padding: 16,
    borderWidth: 1,
    borderColor: colors.successBorder,
    borderRadius: 12,
    backgroundColor: colors.success,
  },
  connectionText: {
    color: colors.text,
    fontSize: 16,
    lineHeight: 24,
  },
  panel: {
    gap: 14,
    padding: 18,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 16,
    backgroundColor: colors.surface,
  },
  heading: {
    color: colors.text,
    fontSize: 23,
    fontWeight: '700',
  },
  sampleLabel: {
    color: colors.goldHover,
    fontSize: 16,
    fontWeight: '700',
  },
  matchCard: {
    gap: 6,
    padding: 14,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 12,
    backgroundColor: colors.raised,
  },
  matchTitle: {
    color: colors.goldHover,
    fontSize: 18,
    fontWeight: '700',
  },
  reason: {
    color: colors.muted,
    fontSize: 15,
    lineHeight: 22,
  },
  footer: {
    gap: 8,
    paddingTop: 8,
  },
  footerText: {
    color: colors.muted,
    fontSize: 15,
    lineHeight: 22,
  },
  poweredBy: {
    color: colors.muted,
    fontSize: 15,
  },
  companyName: {
    color: colors.goldHover,
    fontWeight: '700',
  },
});

export default App;
